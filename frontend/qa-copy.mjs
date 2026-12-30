import assert from "node:assert/strict";
import { chromium } from "playwright";

const browser = await chromium.launch({ channel: "chrome" });
try {
  const page = await browser.newPage({
    permissions: ["clipboard-read", "clipboard-write"],
    reducedMotion: "reduce",
  });
  page.setDefaultTimeout(10000);
  const nav = (name) => page.getByRole("link", { name, exact: true }).click();
  const button = (root, name) =>
    root.getByRole("button", { name, exact: true });
  const dialog = page.getByRole("dialog");
  const rows = page.locator(".credential");
  const response = await page.goto(process.argv[2] || "http://localhost:5173/");
  assert.equal(response.status(), 200);
  const data = page.waitForResponse(
    (r) => new URL(r.url()).pathname === "/api/credentials" && r.ok(),
  );
  await button(page, "Đăng nhập bằng tài khoản mẫu").click();
  const accounts = await (await data).json();
  assert(accounts.length > 1);
  let leaked = false;
  page.on("console", (msg) => {
    if (accounts.some((c) => msg.text().includes(c.password))) leaked = true;
  });
  async function verify(root, account) {
    for (const [field, label] of [
      ["username", "tên đăng nhập"],
      ["password", "mật khẩu"],
    ]) {
      await button(root, "Sao chép " + label).click();
      await page.getByText("Đã sao chép " + label, { exact: true }).waitFor();
      // Compare as a boolean so assertion failures never print clipboard contents.
      assert(
        (await page.evaluate(() => navigator.clipboard.readText())) ===
          account[field],
      );
      assert(!(await root.innerText()).includes(account.password));
    }
  }
  async function verifyRows() {
    await rows.first().waitFor();
    for (const row of await rows.all()) {
      const username = await row.locator(":scope > div").first().innerText();
      const account = accounts.find((c) => c.username === username.trim());
      assert(account);
      await verify(row, account);
      assert((await row.locator(".secret span").innerText()) === "••••••••");
    }
    console.log("Clipboard OK", await rows.count(), "rows");
  }
  await nav("Tài khoản");
  await verifyRows();
  assert.equal(await rows.count(), accounts.length);
  await page.setViewportSize({ width: 390, height: 844 });
  await nav("Khách hàng");
  await page.locator(".people button").first().click();
  await verifyRows();
  await button(rows.first(), "Sửa tài khoản").click();
  const username = await dialog.locator("[name=username]").inputValue();
  const account = accounts.find((c) => c.username === username);
  assert(account);
  await verify(dialog, account);
  assert.equal(
    await dialog.locator("[name=password]").getAttribute("type"),
    "password",
  );
  await page.keyboard.press("Escape");
  await nav("Đơn hàng");
  await button(page, "Thêm đơn").click();
  await dialog.locator("[name=customerId]").selectOption(account.customerId);
  await dialog.locator("[name=credentialId]").selectOption(account.id);
  await verify(dialog, account);
  await dialog.locator("[name=credentialId]").selectOption("");
  await dialog.locator(".copy-login").waitFor({ state: "detached" });
  assert(!leaked);
  await page.evaluate(() => navigator.clipboard.writeText(""));
  console.log("PASS: account editor, linked order and console");
} finally {
  await browser.close();
}
