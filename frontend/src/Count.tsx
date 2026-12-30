import { useState, useEffect } from "react";
import { money } from "./ledger";
export function Count({ value }: { value: number }) {
  const [n, set] = useState(value);
  useEffect(() => {
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) {
      set(value);
      return;
    }
    const start = performance.now();
    let frame = 0;
    function tick(t: number) {
      const p = Math.max(0, Math.min(1, (t - start) / 300));
      set(Math.round(value * (1 - (1 - p) ** 3)));
      if (p < 1) frame = requestAnimationFrame(tick);
    }
    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [value]);
  return <>{money(n)}</>;
}
