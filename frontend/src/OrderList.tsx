import { states, payments, type Order } from "./types";
import { useLedger } from "./context";
import { days, money, outstanding, profit, formatDate } from "./ledger";
export function OrderList({ rows }: { rows: Order[] }) {
  const { customers, edit } = useLedger();
  return (
    <div className="orderList">
      <div className="orderRow headings">
        {[
          "Môn học / Khách hàng",
          "Giá",
          "Tiền tool",
          "Lãi",
          "Trạng thái",
          "Hạn chót",
        ].map((t) => (
          <span key={t}>{t}</span>
        ))}
      </div>
      {rows.map((o) => (
        <button
          key={o.id}
          className="orderRow"
          onClick={() => edit({ kind: "orders", item: o })}
        >
          <span>
            <strong>{o.courseName}</strong>
            <small>{customers.find((c) => c.id === o.customerId)?.name}</small>
          </span>
          <span data-label="Giá">
            {money(o.price)}
            <small>Chưa thu {money(outstanding(o))}</small>
          </span>
          <span data-label="Tiền tool">{money(o.toolCost)}</span>
          <strong data-label="Lãi" className={profit(o) < 0 ? "bad" : "good"}>
            {money(profit(o))}
          </strong>
          <span>
            <span className={"pill " + o.status}>{states[o.status]}</span>
            <small className={o.paymentStatus === "da-thu-du" ? "good" : ""}>
              {payments[o.paymentStatus]}
            </small>
          </span>
          <span
            data-label="Hạn chót"
            className={
              days(o.deadline) < 0 && !["xong", "huy"].includes(o.status)
                ? "bad"
                : ""
            }
          >
            {formatDate(o.deadline)}
          </span>
        </button>
      ))}
    </div>
  );
}
