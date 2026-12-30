import { useState } from "react";
import { ChevronRight, Pencil, ArrowLeft } from "lucide-react";
import { useLedger, matches } from "./context";
import { money, totals } from "./ledger";
import { OrderList } from "./OrderList";
import { CredentialList } from "./CredentialList";
import { Search } from "./Search";
import { Empty } from "./Empty";
export function Customers() {
  const { customers, orders, credentials, edit } = useLedger();
  const [q, set] = useState(""),
    [id, select] = useState("");
  const c = customers.find((x) => x.id === id);
  const results = customers.filter((x) =>
    matches(q, x.name, x.contact, x.note),
  );
  if (!c)
    return (
      <>
        <Search q={q} set={set} placeholder="Tìm theo tên, liên hệ, ghi chú" />
        <div className="people">
          {results.map((x) => (
            <button className="card" key={x.id} onClick={() => select(x.id)}>
              <span className="initial">{x.name.split(" ").at(-1)?.[0]}</span>
              <span>
                <strong>{x.name}</strong>
                <small>{x.contact || "Chưa có liên hệ"}</small>
              </span>
              <ChevronRight />
            </button>
          ))}
        </div>
        {!results.length && (
          <Empty
            kind="customers"
            text="Không tìm thấy khách hàng."
            reset={q ? () => set("") : undefined}
          />
        )}
      </>
    );
  const rows = orders.filter((o) => o.customerId === id),
    accounts = credentials.filter((a) => a.customerId === id),
    t = totals(rows);
  return (
    <>
      <button className="back" onClick={() => select("")}>
        <ArrowLeft />
        Danh sách khách
      </button>
      <article className="card detail">
        <div className="between">
          <h2>{c.name}</h2>
          <button onClick={() => edit({ kind: "customers", item: c })}>
            <Pencil />
            Sửa khách
          </button>
        </div>
        <p>{c.contact || "Chưa có liên hệ"}</p>
        <p>{c.note || "Chưa có ghi chú"}</p>
        <p>
          Đã trả <b className="good">{money(t.paid)}</b> · Tổng lãi{" "}
          <b>{money(t.profit)}</b>
        </p>
      </article>
      <article className="card">
        <div className="between">
          <h2>Tài khoản ({accounts.length})</h2>
          <button onClick={() => edit({ kind: "credentials", customerId: id })}>
            Thêm tài khoản
          </button>
        </div>
        <CredentialList rows={accounts} />
      </article>
      <article className="card">
        <div className="between">
          <h2>Đơn hàng ({rows.length})</h2>
          <button onClick={() => edit({ kind: "orders", customerId: id })}>
            Thêm đơn
          </button>
        </div>
        {rows.length > 0 && <OrderList rows={rows} />}
      </article>
    </>
  );
}
