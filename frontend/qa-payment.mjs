import assert from "node:assert/strict";
import { chromium } from "playwright";

const browser = await chromium.launch({ channel: "chrome" });
try {
  const p = await browser.newPage({ reducedMotion: "reduce" });
  p.setDefaultTimeout(10000);
  const click = (name) => p.getByRole("button", { name, exact: true }).click();
  const nav = (name) => p.getByRole("link", { name, exact: true }).click();
  const amount = async (el) =>
    Number((await el.innerText()).replace(/\D/g, ""));
  const due = () =>
    amount(
      p
        .locator(".metrics article")
        .filter({ hasText: "Tiền chưa thu" })
        .locator("strong"),
    );
  const totals = async () => {
    const row = p.locator(".stat").filter({ hasText: "Tất cả" });
    return Promise.all(
      ["Đã thu", "Chưa thu", "Đơn xong"].map((label) =>
        amount(row.locator('[data-label="' + label + '"]')),
      ),
    );
  };
  const name = "Kiểm thử thanh toán";
  const order = p.locator("button.orderRow").filter({ hasText: name });
  const dialog = p.getByRole("dialog");
  const price = dialog.getByLabel("Giá", { exact: true });
  const paid = dialog.getByLabel("Đã thu", { exact: true });
  const payment = dialog.locator("[name=paymentStatus]");
  const status = dialog.locator("[name=status]");
  const response = await p.goto(process.argv[2] || "http://localhost:5173/");
  assert.equal(response.status(), 200);
  await click("Đăng nhập bằng tài khoản mẫu");
  const before = await due();
  await nav("Thống kê");
  const [initialPaid, initialDue, done] = await totals();
  assert.equal(before, initialDue);
  await nav("Đơn hàng");
  await click("Thêm đơn");
  await dialog.locator("[name=customerId]").selectOption("0");
  await dialog.locator("[name=courseName]").fill(name);
  await price.fill("500000");
  await status.selectOption("xong");
  for (const [key, label, collected] of [
    ["chua-thu", "Chưa thanh toán", 0],
    ["da-coc", "Đã cọc", 200000],
    ["da-thu-du", "Đã thu đủ", 500000],
  ]) {
    await payment.selectOption({ label });
    assert.equal(await paid.isDisabled(), key !== "da-coc");
    if (key === "da-coc") {
      for (const invalid of ["0", "500000", "500001"]) {
        await paid.fill(invalid);
        await click("Lưu");
        await dialog.getByText(/Tiền cọc phải/).waitFor();
      }
      await paid.fill("200000");
    }
    if (key === "da-thu-du") {
      await price.fill("600000");
      assert.equal(await paid.inputValue(), "600.000");
      await price.fill("500000");
    }
    const remaining = 500000 - collected;
    assert.equal(await paid.inputValue(), collected.toLocaleString("vi-VN"));
    await click("Lưu");
    await dialog.waitFor({ state: "detached" });
    await p.getByLabel("Thu tiền", { exact: true }).selectOption(key);
    await order.getByText(label, { exact: true }).waitFor();
    await order
      .getByText("Chưa thu " + remaining.toLocaleString("vi-VN") + "đ", {
        exact: true,
      })
      .waitFor();
    await nav("Tổng quan");
    assert.equal(await due(), before + remaining);
    await nav("Thống kê");
    assert.deepEqual(await totals(), [
      initialPaid + collected,
      initialDue + remaining,
      done + 1,
    ]);
    await nav("Đơn hàng");
    await order.click();
    assert.equal(await status.inputValue(), "xong");
    assert.equal(await payment.inputValue(), key);
    assert.equal(await paid.inputValue(), collected.toLocaleString("vi-VN"));
    console.log(label, { collected, remaining, totalDue: before + remaining });
  }
  await click("Xoá");
  await click("Xác nhận xoá");
  await dialog.waitFor({ state: "detached" });
  await nav("Tổng quan");
  assert.equal(await due(), before);
} finally {
  await browser.close();
}
