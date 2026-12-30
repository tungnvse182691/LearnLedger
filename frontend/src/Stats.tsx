import { useState } from "react";
import { active, totals, money, profit, formatDate } from "./ledger";
import { useLedger } from "./context";
import { Empty } from "./Empty";
import type { Order } from "./types";
function best(rows: Order[], key: "courseName" | "customerId") {
  const groups = new Map<string, number>();
  for (const o of rows)
    groups.set(
      o[key],
      (groups.get(o[key]) || 0) + (key === "courseName" ? 1 : profit(o)),
    );
  return [...groups].sort((a, b) => b[1] - a[1])[0];
}
export function Stats() {
  const { orders, customers } = useLedger();
  const [from, start] = useState(""),
    [to, end] = useState("");
  const rows = active(orders).filter(
    (o) =>
      (!from || o.receivedDate >= from) &&
      (!to || o.receivedDate.slice(0, 7) <= to),
  );
  const months = [...new Set(rows.map((o) => o.receivedDate.slice(0, 7)))]
    .sort()
    .reverse();
  const course = best(rows, "courseName"),
    person = best(rows, "customerId");
  const labels = [
    "Tháng",
    "Doanh thu",
    "Chi tool",
    "Lãi",
    "Đã thu",
    "Chưa thu",
    "Đơn xong",
  ];
  return (
    <>
      <div className="filters">
        <label>
          Từ tháng
          <input
            type="month"
            value={from}
            onChange={(e) => start(e.target.value)}
          />
        </label>
        <label>
          Đến tháng
          <input
            type="month"
            value={to}
            onChange={(e) => end(e.target.value)}
          />
        </label>
        <button
          className="secondary"
          onClick={() => {
            start("");
            end("");
          }}
        >
          Toàn thời gian
        </button>
      </div>
      {rows.length ? (
        <>
          <div className="people">
            <article className="card">
              Môn làm nhiều nhất
              <h2>
                {course[0]} · {course[1]} đơn
              </h2>
            </article>
            <article className="card">
              Khách mang lại lãi nhiều nhất
              <h2>
                {customers.find((c) => c.id === person[0])?.name} ·{" "}
                {money(person[1])}
              </h2>
            </article>
          </div>
          <div className="card">
            <div className="stat headings">
              {labels.map((l) => (
                <span key={l}>{l}</span>
              ))}
            </div>
            {[
              ...months.map((m) => totals(rows, m)),
              ...(from || to ? [{ ...totals(rows), month: "Đã chọn" }] : []),
              { ...totals(orders), month: "Tất cả" },
            ].map((t) => (
              <div className="stat" key={t.month}>
                {[
                  formatDate(t.month),
                  money(t.revenue),
                  money(t.tool),
                  money(t.profit),
                  money(t.paid),
                  money(t.due),
                  t.done,
                ].map((v, i) => (
                  <span
                    key={i}
                    data-label={labels[i]}
                    className={
                      i === 3 && t.profit < 0
                        ? "bad"
                        : i === 3 || i === 4
                          ? "good"
                          : ""
                    }
                  >
                    {v}
                  </span>
                ))}
              </div>
            ))}
          </div>
        </>
      ) : (
        <Empty
          text="Không có đơn trong khoảng tháng này."
          reset={
            from || to
              ? () => {
                  start("");
                  end("");
                }
              : undefined
          }
        />
      )}
    </>
  );
}
