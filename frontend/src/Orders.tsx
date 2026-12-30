import { useState } from "react";
import { useSearchParams } from "react-router-dom";
import { ArrowDownUp } from "lucide-react";
import { useLedger, matches } from "./context";
import { states, payments } from "./types";
import { OrderList } from "./OrderList";
import { Search } from "./Search";
import { Empty } from "./Empty";
export function Orders() {
  const { orders, customers } = useLedger();
  const [params, setParams] = useSearchParams();
  const [q, set] = useState(""),
    [paid, pay] = useState(""),
    [asc, sort] = useState(true);
  const status = params.get("trang-thai") || "";
  const rows = orders
    .filter(
      (o) =>
        (!status || o.status === status) &&
        (!paid || o.paymentStatus === paid) &&
        matches(
          q,
          o.courseName,
          customers.find((c) => c.id === o.customerId)?.name || "",
        ),
    )
    .sort((a, b) => (asc ? 1 : -1) * a.deadline.localeCompare(b.deadline));
  return (
    <>
      <div className="filters">
        <Search q={q} set={set} placeholder="Tìm khách hàng, môn học" />
        <select
          aria-label="Trạng thái"
          value={status}
          onChange={(e) => setParams({ "trang-thai": e.target.value })}
        >
          <option value="">Mọi trạng thái</option>
          {Object.entries(states).map(([k, v]) => (
            <option key={k} value={k}>
              {v}
            </option>
          ))}
        </select>
        <select
          aria-label="Thu tiền"
          value={paid}
          onChange={(e) => pay(e.target.value)}
        >
          <option value="">Mọi thanh toán</option>
          {Object.entries(payments).map(([k, v]) => (
            <option key={k} value={k}>
              {v}
            </option>
          ))}
        </select>
        <button className="secondary" onClick={() => sort(!asc)}>
          <ArrowDownUp />
          {asc ? "Hạn gần nhất" : "Hạn xa nhất"}
        </button>
      </div>
      {rows.length ? (
        <div className="card">
          <OrderList rows={rows} />
        </div>
      ) : (
        <Empty
          text="Không có đơn phù hợp."
          reset={
            orders.length
              ? () => {
                  set("");
                  pay("");
                  setParams({});
                }
              : undefined
          }
        />
      )}
    </>
  );
}
