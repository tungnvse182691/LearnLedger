import { Copy, Pencil } from "lucide-react";
import { useLedger } from "./context";
import { Secret } from "./Secret";
import type { Credential } from "./types";
export function CredentialList({ rows }: { rows: Credential[] }) {
  const { edit, notify } = useLedger();
  async function copy(value: string) {
    try {
      await navigator.clipboard.writeText(value);
      notify("Đã sao chép");
    } catch {
      notify("Không thể sao chép. Kiểm tra quyền trình duyệt.");
    }
  }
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
            <button
              aria-label="Sao chép tên đăng nhập"
              onClick={() => copy(c.username)}
            >
              <Copy />
            </button>
          </div>
          <div>
            <Secret value={c.password} />
            <button
              aria-label="Sao chép mật khẩu"
              onClick={() => copy(c.password)}
            >
              <Copy />
            </button>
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
