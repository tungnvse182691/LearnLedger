import { useLocation } from "react-router-dom";
export function Loading() {
  const path = useLocation().pathname;
  const home = path === "/";
  const cards = path === "/khach-hang" || path === "/thong-ke";
  const rows = [0, 1, 2, 3];
  return (
    <div className="loading" role="status" aria-label="Đang tải">
      {path === "/dang-nhap" ? (
        <div className="login">
          <div className="card skeleton-login">
            {rows.map((n) => (
              <i key={n} />
            ))}
          </div>
        </div>
      ) : (
        <>
          {home ? (
            <>
              <div className="metrics">
                {rows.map((n) => (
                  <div key={n} className="card">
                    <i />
                    <i />
                    <i />
                  </div>
                ))}
              </div>
              <div className="panels">
                <div className="card">
                  <i />
                  <div className="skeleton-chart">
                    {[32, 60, 44, 70, 50, 88].map((h) => (
                      <i key={h} style={{ height: h + "%" }} />
                    ))}
                  </div>
                </div>
                <div className="card">
                  {rows.map((n) => (
                    <div key={n} className="skeleton-line">
                      <i />
                      <i />
                    </div>
                  ))}
                </div>
              </div>
            </>
          ) : (
            <i className="skeleton-filter" />
          )}
          {cards && (
            <div className="people">
              {rows.slice(0, path === "/thong-ke" ? 2 : 4).map((n) => (
                <div key={n} className="card">
                  <i />
                  <i />
                </div>
              ))}
            </div>
          )}
          {path !== "/khach-hang" && (
            <div className="card">
              {rows.map((n) => (
                <div key={n} className="skeleton-line">
                  {[1, 2, 3, 4, 5].map((k) => (
                    <i key={k} />
                  ))}
                </div>
              ))}
            </div>
          )}
        </>
      )}
    </div>
  );
}
