import { chromium } from "playwright";
import { mkdir } from "node:fs/promises";
await mkdir("../screenshots", { recursive: true });
import assert from "node:assert/strict";
const browser = await chromium.launch({ channel: "chrome", headless: true });
try {
  const p = await browser.newPage({
    viewport: { width: 1440, height: 1000 },
    permissions: ["clipboard-read", "clipboard-write"],
  });
  p.setDefaultTimeout(4500);
  p.on("pageerror", (e) => {
    throw e;
  });
  p.on("console", (m) => {
    if (m.type() === "error" && !m.text().includes("401 (Unauthorized)"))
      throw Error("Lỗi trên trình duyệt");
    assert(!m.text().includes("MatKhauGia"));
  });
  const click = async (name) =>
    p.getByRole("button", { name, exact: true }).first().click();
  const nav = async (name) =>
    p.getByRole("link", { name, exact: true }).click();
  const wait = (ms) => p.waitForTimeout(ms);
  const check = async () => {
    await wait(450);
    const result = await p.evaluate(() => [
      innerWidth,
      document.documentElement.scrollWidth,
      [...document.querySelectorAll("a,button,input,select")]
        .filter(
          (e) => e.offsetWidth && (e.offsetWidth < 44 || e.offsetHeight < 44),
        )
        .map((e) => e.outerHTML.slice(0, 60)),
      [...document.querySelectorAll("main *,aside *,dialog *,.login *")]
        .filter((e) => e.clientWidth && e.scrollWidth > e.clientWidth + 2)
        .map((e) => e.tagName + e.className)
        .slice(0, 6),
    ]);
    console.log(p.url(), result);
    assert.deepEqual(result, [result[0], result[0], [], []]);
  };
  await p.goto("http://localhost:5173/don-hang");
  await p.waitForURL("**/dang-nhap");
  const mode = () =>
    p.evaluate(() => getComputedStyle(document.documentElement).colorScheme);
  const capture = async (page, width, theme) => {
    await p.screenshot({
      path: `../screenshots/${page}-${width}-${theme}-v2.png`,
      fullPage: width !== 390,
    });
  };
  assert.equal(await mode(), "dark");
  for (const width of [1440, 390]) {
    await p.setViewportSize({ width, height: width === 390 ? 844 : 1000 });
    await check();
    await capture("dang-nhap", width, "toi");
    await click("Chế độ sáng");
    await p.reload();
    await p.locator(".login").waitFor();
    assert.equal(await mode(), "light");
    await check();
    await capture("dang-nhap", width, "sang");
    await click("Chế độ tối");
  }
  await p.locator("input").first().fill("sai");
  await p.locator("input").last().fill("sai");
  await click("Đăng nhập");
  await p.locator("[role=alert]").waitFor();

  await p.emulateMedia({ reducedMotion: "no-preference" });
  await p.evaluate(() => {
    window.counts = new Set();
    const observer = new MutationObserver(() => {
      const n = document.querySelector(".metrics strong");
      if (n) window.counts.add(n.textContent);
    });
    observer.observe(document.body, {
      subtree: true,
      childList: true,
      characterData: true,
    });
    setTimeout(() => observer.disconnect(), 12000);
  });
  await click("Đăng nhập bằng tài khoản mẫu");
  await p.locator(".metrics strong").first().waitFor();

  await wait(500);
  const frames = await p.evaluate(() => window.counts.size);
  assert(frames > 2);
  console.log("Số giá trị đếm", frames);
  await p.locator(".bars").last().hover();
  const tip = p.getByRole("tooltip");
  await tip.waitFor();
  assert.match(await tip.innerText(), /Doanh thu.*đ/s);
  console.log(await tip.innerText());
  await p.mouse.move(0, 0);
  for (const page of ["Đơn hàng", "Khách hàng"]) {
    await nav(page);
    await p.locator("input[type=search]").waitFor();
    await p.keyboard.press("/");
    assert(
      await p
        .locator("input[type=search]")
        .evaluate((e) => e === document.activeElement),
    );
    await p.keyboard.press("/");
    assert.equal(await p.locator("input[type=search]").inputValue(), "/");
    await p.locator("input[type=search]").fill("");
  }
  await p.emulateMedia({ reducedMotion: "reduce" });
  await nav("Tổng quan");
  assert.equal(
    await p
      .locator(".bars i")
      .first()
      .evaluate((e) => getComputedStyle(e).animationName),
    "none",
  );
  await p.emulateMedia({ reducedMotion: "no-preference" });
  await nav("Đơn hàng");
  for (const width of [1440, 390, 768, 1024]) {
    await p.setViewportSize({ width, height: width === 390 ? 844 : 1000 });
    for (const [index, name] of [
      "Tổng quan",
      "Đơn hàng",
      "Tài khoản",
      "Khách hàng",
      "Thống kê",
    ].entries()) {
      await nav(name);
      await check();
      if (index < 2 && [1440, 390].includes(width))
        await capture(
          ["tong-quan", "don-hang", "tai-khoan"][index],
          width,
          "toi",
        );
      await click("Chế độ sáng");
      assert.equal(await mode(), "light");
      if (width === 1440 && !index) {
        await p.reload();
        await p.locator(".metrics strong").first().waitFor();
        assert.equal(await mode(), "light");
      }
      await check();
      if (index < 2 && [1440, 390].includes(width))
        await capture(
          ["tong-quan", "don-hang", "tai-khoan"][index],
          width,
          "sang",
        );
      await click("Chế độ tối");
      assert.equal(await mode(), "dark");
      assert.equal(
        await p.evaluate(() => localStorage.getItem("learnledger.theme")),
        "dark",
      );
    }
  }
  await p.setViewportSize({ width: 390, height: 844 });
  await nav("Tổng quan");
  await wait(500);
  const metrics = () =>
    p
      .locator(".metrics strong")
      .evaluateAll((es) =>
        es.map((e) => Number(e.textContent.replace(/\D/g, ""))),
      );
  const before = await metrics();
  await click("Thêm đơn");
  await check();
  await p.locator("[name=customerId]").selectOption("0");
  await p.locator("[name=courseName]").fill("Môn kiểm thử");
  for (const [i, v] of ["500000", "120000"].entries()) {
    let input = p.locator("[inputmode=numeric]").nth(i);
    await input.click();
    await input.pressSequentially(v, { delay: 45 });
  }
  console.log(await p.locator(".calc").innerText());
  assert((await p.locator(".calc").innerText()).includes("380.000"));
  await click("Lưu");
  await p.locator("dialog").waitFor({ state: "detached" });

  await p.locator(".toast").waitFor();
  console.log(await p.locator(".toast").innerText());
  await wait(550);
  const after = await metrics();
  console.log(before, after);
  assert.deepEqual(
    after.map((v, i) => v - before[i]),
    [380000, 500000, 120000, 500000],
  );
  await nav("Đơn hàng");
  await p.locator("[type=search]").fill("kiểm thử");
  await p.locator('[aria-label="Trạng thái"]').selectOption("dang-lam");
  await p.locator(".empty").waitFor();
  await p.locator('[aria-label="Trạng thái"]').selectOption("chua-lam");
  await p.locator('[aria-label="Thu tiền"]').selectOption("chua-thu");
  await p.getByText("Môn kiểm thử").click();
  await p.locator("[name=courseName]").fill("Môn kiểm thử sửa");
  await click("Lưu");
  await p.getByText("Môn kiểm thử sửa").click();
  await click("Xoá");
  await click("Xác nhận xoá");
  await p.locator(".empty").waitFor();
  await nav("Tài khoản");
  await click("Hiện mật khẩu");
  await click("Sao chép mật khẩu");
  await p.getByText("Đã sao chép").waitFor();
  assert(
    await p.evaluate(
      async () =>
        (await navigator.clipboard.readText()) ===
        document.querySelector(".secret span").textContent,
    ),
  );
  await wait(15100);
  assert.equal(await p.locator(".secret span").first().innerText(), "••••••••");
  await nav("Khách hàng");
  await click("Thêm khách");
  await p.locator("[name=name]").fill("Khách kiểm thử");
  await click("Lưu");
  await p.getByText("Khách kiểm thử", { exact: true }).first().click();
  await click("Thêm tài khoản");
  await p.locator("[name=username]").fill("thu@example.invalid");
  await p.locator("[name=password]").fill("GiaLap123");
  await click("Lưu");
  await p.getByText("thu@example.invalid").waitFor();
  await click("Sửa tài khoản");
  await p.locator("[name=platform]").fill("Coursera mẫu");
  await click("Lưu");
  await p.getByText("Coursera mẫu").waitFor();
  await click("Sửa tài khoản");
  await click("Xoá");
  await click("Xác nhận xoá");
  await p.getByText("Coursera mẫu").waitFor({ state: "detached" });
  await click("Sửa khách");
  await p.locator("[name=contact]").fill("Liên hệ mẫu");
  await click("Lưu");
  await p.getByText("Liên hệ mẫu").waitFor();
  await click("Sửa khách");
  await click("Xoá");
  await click("Xác nhận xoá");
  await p.getByText("Khách kiểm thử").waitFor({ state: "detached" });
  await nav("Thống kê");
  await p.locator("[type=month]").first().fill("2099-01");
  await click("Xoá bộ lọc");
  await p.locator(".stat:not(.headings)").first().waitFor();
  await click("Đăng xuất");
  await p.waitForURL("**/dang-nhap");
  console.log("PASS");
} finally {
  await browser.close();
}
