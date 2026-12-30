import { useState } from "react";
import { useLedger, matches } from "./context";
import { CredentialList } from "./CredentialList";
import { Empty } from "./Empty";
import { Search } from "./Search";
export function Accounts() {
  const { customers, credentials } = useLedger();
  const [q, set] = useState("");
  const groups = customers
    .map((c) => ({
      c,
      rows: credentials.filter(
        (a) =>
          a.customerId === c.id &&
          matches(q, c.name, a.platform, a.username, a.note),
      ),
    }))
    .filter((g) => g.rows.length);
  return (
    <>
      <Search q={q} set={set} placeholder="Tìm khách, tên đăng nhập" />
      {groups.map(({ c, rows }) => (
        <article className="card group" key={c.id}>
          <h2>
            {c.name} <small>({rows.length})</small>
          </h2>
          <CredentialList rows={rows} />
        </article>
      ))}
      {!groups.length && (
        <Empty
          kind="credentials"
          text="Không có tài khoản phù hợp."
          reset={q ? () => set("") : undefined}
        />
      )}
    </>
  );
}
