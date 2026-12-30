import { Pencil } from "lucide-react";
import { CopyCredential } from "./CopyCredential";
import { useLedger } from "./context";
import { Secret } from "./Secret";
import type { Credential } from "./types";
export function CredentialList({ rows }: { rows: Credential[] }) {
  const { edit } = useLedger();
  return (
    <>
      {rows.map((c) => (
        <div key={c.id} className="credential">
          <span>
            <strong>{c.platform}</strong>
            <small>{c.note}</small>
          </span>
          <div>
            {c.username}
            <CopyCredential account={c} field="username" />
          </div>
          <div>
            <Secret value={c.password} />
            <CopyCredential account={c} field="password" />
          </div>
          <button
            aria-label="Sửa tài khoản"
            onClick={() => edit({ kind: "credentials", item: c })}
          >
            <Pencil />
          </button>
        </div>
      ))}
    </>
  );
}
