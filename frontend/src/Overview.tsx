import { TrendingUp, Wallet, Clock3, Coins, ArrowRight } from "lucide-react";
import { Link } from "react-router-dom";
import { useLedger } from "./context";
import { days } from "./ledger";
import { OrderList } from "./OrderList";
import { Empty } from "./Empty";
import { Chart } from "./Chart";
import { Count } from "./Count";
export function Overview() {
  const {
    summary: { current, months, due, urgent, working },
    orders,
    customers,
    edit,
  } = useLedger();
  const prev = months[4];
  const cards = [
    ["Lãi tháng này", current.profit, TrendingUp, prev.profit],
    ["Doanh thu tháng", current.revenue, Wallet, prev.revenue],
    ["Chi tool tháng", current.tool, Coins, prev.tool],
    ["Tiền chưa thu", due, Clock3, null],
  ] as const;
  return (
    <>
      <div className="metrics">
        {cards.map(([label, value, Icon, last]) => (
          <article className="card" key={label}>
            <div className="between">
              {label}
              <Icon />
            </div>
            <strong
              className={
                value < 0 ? "bad" : label === cards[0][0] ? "good" : ""
              }
            >
              <Count value={value} />
            </strong>
            <small>
              {last === null ? (
                orders.filter(
                  (o) => o.status !== "huy" && o.price > o.paidAmount,
                ).length + " đơn chưa thu đủ"
              ) : last ? (
                <>
                  <b
                    className={
                      (label === cards[2][0] ? value <= last : value >= last)
                        ? "good"
                        : "warn"
                    }
                  >
                    {value > last ? "+" : ""}
                    {((value - last) / Math.abs(last)).toLocaleString("vi-VN", {
                      style: "percent",
                      maximumFractionDigits: 1,
                    })}
                  </b>{" "}
                  so với tháng trước
                </>
              ) : (
                "Tháng trước chưa có số liệu"
              )}
            </small>
          </article>
        ))}
      </div>
      <div className="panels">
        <Chart />
        <article className="card urgent">
          <div className="between">
            <h2>Sắp tới hạn</h2>
            <small>Trong 7 ngày</small>
          </div>
          {urgent.map((o) => {
            const d = days(o.deadline);
            return (
              <button
                key={o.id}
                onClick={() => edit({ kind: "orders", item: o })}
              >
                <i
                  aria-hidden="true"
                  className={d < 0 ? "overdue" : d <= 3 ? "soon" : "upcoming"}
                />
                <span>
                  {o.courseName}
                  <small>
                    {customers.find((c) => c.id === o.customerId)?.name}
                  </small>
                </span>
                <b className={"pill " + (d < 0 ? "bad" : "warn")}>
                  {d < 0
                    ? "Quá " + -d + " ngày"
                    : d
                      ? "Còn " + d + " ngày"
                      : "Hôm nay"}
                </b>
              </button>
            );
          })}
          {!urgent.length && <Empty text="Không có đơn sắp tới hạn." />}
        </article>
      </div>
      <article className="card">
        <div className="between">
          <h2>Đơn đang làm ({working})</h2>
          <Link to="/don-hang?trang-thai=dang-lam">
            Xem tất cả <ArrowRight />
          </Link>
        </div>
        {working ? (
          <OrderList rows={orders.filter((o) => o.status === "dang-lam")} />
        ) : (
          <Empty text="Chưa có đơn đang làm." />
        )}
      </article>
    </>
  );
}
