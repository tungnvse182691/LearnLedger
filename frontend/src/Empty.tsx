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
      <svg
        className="empty-art"
        viewBox="0 0 112 88"
        fill="none"
        stroke="currentColor"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <ellipse
          cx="56"
          cy="76"
          rx="48"
          ry="5"
          fill="var(--soft)"
          stroke="none"
        />
        <rect
          x="24"
          y="8"
          width="56"
          height="68"
          rx="8"
          fill="var(--color-raised)"
        />
        <path d="M36 8v68M20 24h8m-8 16h8m-8 16h8M46 23h24M46 35h18M46 47h10" />
        <circle
          cx="77"
          cy="54"
          r="14"
          fill="var(--color-panel)"
          stroke="var(--accent-text)"
        />
        <path d="m87 64 11 11" stroke="var(--accent-text)" strokeWidth="5" />
      </svg>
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
