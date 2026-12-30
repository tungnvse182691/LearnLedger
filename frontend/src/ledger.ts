import type { Order, DashboardSummary, Month } from "./types";
export const number = (n: number) => n.toLocaleString("vi-VN");
export const money = (n: number) => number(n) + "đ";
export const profit = (o: Order) => o.price - o.toolCost - o.otherCost;
export const outstanding = (o: Pick<Order, "price" | "paidAmount">) =>
  o.price - o.paidAmount;
export function date(offset = 0, months = 0) {
  const d = new Date();
  return new Date(
    Date.UTC(
      d.getFullYear(),
      d.getMonth() + months,
      months ? 8 : d.getDate() + offset,
    ),
  )
    .toISOString()
    .slice(0, 10);
}
export const formatDate = (d: string) => d.split("-").reverse().join("/");
export const days = (d: string) =>
  (Date.parse(d) - Date.parse(date())) / 86400000;
export const payment = (price: number, paid: number) =>
  paid === price ? "da-thu-du" : paid ? "da-coc" : "chua-thu";
export const active = (orders: Order[]) =>
  orders.filter((o) => o.status !== "huy");
export function totals(orders: Order[], month = ""): Month {
  return active(orders)
    .filter((o) => o.receivedDate.startsWith(month))
    .reduce(
      (t, o) => ({
        month,
        revenue: t.revenue + o.price,
        tool: t.tool + o.toolCost,
        profit: t.profit + profit(o),
        paid: t.paid + o.paidAmount,
        due: t.due + outstanding(o),
        done: t.done + Number(o.status === "xong"),
      }),
      { month, revenue: 0, tool: 0, profit: 0, paid: 0, due: 0, done: 0 },
    );
}
export function summary(orders: Order[]): DashboardSummary {
  const months = Array.from({ length: 6 }, (_, i) =>
    totals(orders, date(0, i - 5).slice(0, 7)),
  );
  const all = totals(orders);
  return {
    months,
    current: months[5],
    allProfit: all.profit,
    due: all.due,
    working: orders.filter((o) => o.status === "dang-lam").length,
    urgent: active(orders)
      .filter((o) => o.status !== "xong" && days(o.deadline) <= 7)
      .sort((a, b) => a.deadline.localeCompare(b.deadline)),
  };
}
