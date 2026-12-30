import { useLedger } from "./context";
import { money } from "./ledger";
export function Chart() {
  const {
    summary: { months },
  } = useLedger();
  const max = Math.max(1, ...months.map((m) => m.revenue)),
    min = Math.min(0, ...months.map((m) => m.profit));
  const step = 10 ** Math.floor(Math.log10(max - min));
  const gap = (Math.ceil(((max - min) / step) * 2) / 8) * step;
  const low = Math.floor(min / gap) * gap;
  const count = Math.ceil((max - low) / gap);
  const pct = (v: number) => (100 * v) / (count * gap) + "%";
  return (
    <article className="card chart">
      <div className="between">
        <h2>6 tháng gần nhất</h2>
        <div className="legend">
          <span>Doanh thu</span>
          <span>Lãi</span>
        </div>
      </div>
      <div className="plot">
        {Array.from({ length: count + 1 }, (_, i) => (
          <div className="gridline" key={i} style={{ bottom: pct(i * gap) }}>
            <small>
              {Intl.NumberFormat("vi-VN", {
                notation: "compact",
                maximumFractionDigits: 2,
              }).format(low + i * gap)}
            </small>
          </div>
        ))}
        {months.map((m, index) => (
          <div className="bars" key={m.month} tabIndex={0}>
            {[m.revenue, m.profit].map((v, i) => (
              <i
                key={i}
                style={{
                  animationDelay: index * 24 + "ms",
                  transformOrigin: v < 0 ? "top" : "bottom",
                  height: pct(Math.abs(v)),
                  bottom: pct(Math.min(0, v) - low),
                }}
              />
            ))}
            <small>T{Number(m.month.slice(5))}</small>
            <div className="tip" role="tooltip">
              <strong>Tháng {m.month.split("-").reverse().join("/")}</strong>
              <span>
                Doanh thu <b>{money(m.revenue)}</b>
              </span>

              <span>
                Lãi{" "}
                <b className={m.profit < 0 ? "bad" : "good"}>
                  {money(m.profit)}
                </b>
              </span>
            </div>
          </div>
        ))}
      </div>
    </article>
  );
}
