import { Copy } from "lucide-react";
import { useLedger } from "./context";
import type { Credential } from "./types";

type Login = Pick<Credential, "username" | "password">;

export function CopyCredential({
  account,
  field,
  showLabel = false,
}: {
  account: Login;
  field: keyof Login;
  showLabel?: boolean;
}) {
  const { notify } = useLedger();
  const label = field === "username" ? "tên đăng nhập" : "mật khẩu";
  async function copy() {
    try {
      await navigator.clipboard.writeText(account[field]);
      notify("Đã sao chép " + label);
    } catch {
      notify("Không thể sao chép. Kiểm tra quyền trình duyệt.");
    }
  }
  return (
    <button
      type="button"
      title={"Sao chép " + label}
      aria-label={"Sao chép " + label}
      onClick={copy}
      disabled={!account[field]}
    >
      <Copy />
      {showLabel && "Sao chép " + label}
    </button>
  );
}

export function CopyLogin({ account }: { account: Login }) {
  return (
    <div className="wide copy-login">
      <CopyCredential account={account} field="username" showLabel />
      <CopyCredential account={account} field="password" showLabel />
    </div>
  );
}
