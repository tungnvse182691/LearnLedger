import assert from "node:assert/strict";
import { chromium } from "playwright";

const browser = await chromium.launch({ channel: "chrome" });
try {
  const page = await browser.newPage({ reducedMotion: "reduce" });
  page.setDefaultTimeout(10000);
  const button = (name) =>
    page.getByRole("button", { name, exact: true }).first();
  const nav = (name) => page.getByRole("link", { name, exact: true }).click();
  const dialog = page.getByRole("dialog");
  const response = await page.goto(process.argv[2] || "http://localhost:5173/");
  assert.equal(response.status(), 200);
  await button("Đăng nhập bằng tài khoản mẫu").click();
  await page.locator(".metrics").waitFor();

  async function check(opener, title) {
    for (const method of ["outside", "X", "Escape"]) {
      await opener.click();
      await dialog.getByRole("heading", { name: title, exact: true }).click();
      const box = await dialog.boundingBox();
      assert(box && box.y > 5);
      // Padding belongs to the dialog even when the dialog itself is the target.
      await page.mouse.click(box.x + 8, box.y + 20);
      assert(await dialog.isVisible());
      await dialog.locator("input").first().click();
      assert(await dialog.isVisible());
      if (method === "outside") await page.mouse.click(3, 3);
      else if (method === "X") await button("Đóng").click();
      else await page.keyboard.press("Escape");
      await dialog.waitFor({ state: "detached" });
    }
    console.log(title, "PASS", page.viewportSize().width);
  }

  await nav("Đơn hàng");
  for (const width of [1366, 390]) {
    await page.setViewportSize({ width, height: 844 });
    await check(button("Thêm đơn"), "Thêm đơn hàng");
    await check(page.locator("button.orderRow").first(), "Sửa đơn hàng");
  }
  await nav("Khách hàng");
  await check(button("Thêm khách"), "Thêm khách hàng");
  await page.locator(".people button").first().click();
  await check(button("Sửa khách"), "Sửa khách hàng");
  await nav("Tài khoản");
  await check(button("Thêm tài khoản"), "Thêm tài khoản");
  await check(button("Sửa tài khoản"), "Sửa tài khoản");
} finally {
  await browser.close();
}
