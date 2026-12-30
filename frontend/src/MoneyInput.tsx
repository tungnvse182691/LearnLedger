import { number } from "./ledger";
export function MoneyInput({
  label,
  value,
  set,
  disabled = false,
}: {
  label: string;
  value: number;
  set: (n: number) => void;
  disabled?: boolean;
}) {
  return (
    <label>
      {label}
      <input
        inputMode="numeric"
        disabled={disabled}
        value={number(value)}
        onFocus={(e) => e.target.select()}
        onChange={(e) => {
          const el = e.target;
          const right = el.value
            .slice(el.selectionStart ?? 0)
            .replace(/\D/g, "").length;
          const n = Number(el.value.replace(/\D/g, "").slice(0, 12));
          set(n);
          requestAnimationFrame(() => {
            let p = el.value.length,
              count = right;
            while (p && count) {
              if (/\d/.test(el.value[--p])) count--;
            }
            el.setSelectionRange(p, p);
          });
        }}
      />
    </label>
  );
}
