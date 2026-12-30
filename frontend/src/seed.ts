import { date, payment } from "./ledger";
import type { Data, Order } from "./types";
export function seed(): Data {
  const customers = [
    "Mây",
    "Nắng",
    "Gió",
    "Biển",
    "Lá",
    "Trăng",
    "Sao",
    "Mưa",
  ].map((name, i) => ({
    id: String(i),
    name: "Khách " + name,
    contact: "Zalo mẫu LL0" + (i + 1),
    note: "Khách mẫu nhóm " + ((i % 2) + 1),
    createdAt: date(0, -5),
  }));
  const credentials = Array.from({ length: 10 }, (_, i) => ({
    id: String(i),
    customerId: String(i % 8),
    username: "hocvien" + (i + 1) + "@example.invalid",
    platform: "Coursera",
    password: "MatKhauGia123" + i,
    note: "Tài khoản mẫu " + (i + 1),
    updatedAt: date(),
  }));
  const orders = [
    450, 320, 680, 550, 480, 750, 920, 680, 1250, 880, 550, 720, 960, 650,
  ].map((p, i): Order => {
    const price = p * 1000,
      paidAmount = i < 10 ? price : i % 2 ? 200000 : 0;
    const receivedDate =
      i < 9
        ? date(0, Math.floor(i / 2) - 5)
        : date(-Math.min(5, new Date().getDate() - 1));
    const deadline = i < 9 ? receivedDate : date([-1, 2, 4, 7, 10][i - 9]);
    const status = i < 9 ? "xong" : i === 12 ? "chua-lam" : "dang-lam";
    return {
      id: String(i),
      customerId: String(i % 8),
      credentialId: String(i % 8),
      courseName: [
        "Phân tích dữ liệu",
        "Tư duy thiết kế",
        "Quản trị dự án",
        "Lập trình Python",
        "Tiếp thị số",
        "Thiết kế trải nghiệm",
        "Khoa học dữ liệu",
      ][i % 7],
      price,
      paidAmount,
      toolCost: Math.round(p / 40) * 10000,
      otherCost: i % 3 ? 0 : 20000,
      receivedDate,
      deadline,
      status,
      paymentStatus: payment(price, paidAmount),
      completedDate: i < 9 ? deadline : "",
      note: "",
    };
  });
  return { customers, credentials, orders };
}
