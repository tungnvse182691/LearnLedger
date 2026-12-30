import { useLedger } from "./context";
import type { Kind } from "./types";
export function Empty({
  kind = "orders",
  reset,
  text = "Chưa có dữ liệu để hiển thị.",
}: {
  kind?: Kind;
  reset?: () => void;
  text?: string;
}) {
  const { edit } = useLedger();
  return (
    <div className="empty">
      {text}
      <button onClick={reset || (() => edit({ kind }))}>
        {reset
          ? "Xoá bộ lọc"
          : kind === "orders"
            ? "Thêm đơn"
            : kind === "customers"
              ? "Thêm khách"
              : "Thêm tài khoản"}
      </button>
    </div>
  );
}
