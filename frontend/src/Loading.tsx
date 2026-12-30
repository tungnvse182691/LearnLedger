import { useLocation } from "react-router-dom";
export function Loading() {
  const home = useLocation().pathname === "/";
  return (
    <div className="loading" role="status" aria-label="Đang tải">
      {home && (
        <>
          <div className="metrics">
            {[1, 2, 3, 4].map((k) => (
              <i key={k} />
            ))}
          </div>
          <div className="panels">
            <i />
            <i />
          </div>
        </>
      )}
      {[1, 2, 3, 4].map((k) => (
        <i key={k} />
      ))}
    </div>
  );
}
