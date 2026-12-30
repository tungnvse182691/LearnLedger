import { ThemeToggle } from "./ThemeToggle";
import { useRef, useState, useEffect } from "react";
import {
  NavLink,
  Navigate,
  Route,
  Routes,
  useLocation,
} from "react-router-dom";
import {
  LayoutDashboard,
  ClipboardList,
  Users,
  KeyRound,
  ChartColumn,
  LogOut,
  Plus,
  CalendarDays,
} from "lucide-react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { dashboard } from "./api/dashboard";
import { services } from "./api/services";
import { context } from "./context";
import type { Editor, Kind } from "./types";
import { Brand } from "./Brand";
import { Loading } from "./Loading";
import { Overview } from "./Overview";
import { Orders } from "./Orders";
import { Customers } from "./Customers";
import { Accounts } from "./Accounts";
import { Stats } from "./Stats";
import { EditDialog } from "./EditDialog";
const pages = [
  ["/", "Tổng quan", LayoutDashboard, Overview],
  ["/don-hang", "Đơn hàng", ClipboardList, Orders],
  ["/khach-hang", "Khách hàng", Users, Customers],
  ["/tai-khoan", "Tài khoản", KeyRound, Accounts],
  ["/thong-ke", "Thống kê", ChartColumn, Stats],
] as const;
export function Workspace({ logout }: { logout: () => Promise<void> }) {
  const client = useQueryClient(),
    loc = useLocation();
  const [editor, edit] = useState<Editor>(),
    [message, setMessage] = useState("");
  const timer = useRef<number>(0);
  function notify(s: string) {
    setMessage(s);
    clearTimeout(timer.current);
    timer.current = window.setTimeout(() => setMessage(""), 2200);
  }
  const a = useQuery({
    queryKey: ["data", "customers"],
    queryFn: services.customers.list,
  });
  const b = useQuery({
    queryKey: ["data", "credentials"],
    queryFn: services.credentials.list,
  });
  const c = useQuery({
    queryKey: ["data", "orders"],
    queryFn: services.orders.list,
  });
  const d = useQuery({ queryKey: ["data", "summary"], queryFn: dashboard });
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [loc.pathname]);
  const index = pages.findIndex(([path]) => path === loc.pathname);
  if (index < 0) return <Navigate replace to="/" />;
  const kind: Kind =
    index === 2 ? "customers" : index === 3 ? "credentials" : "orders";
  const toast = message && (
    <div role="status" className="toast">
      {message}
    </div>
  );
  const exit = (
    <button
      className="exit"
      aria-label="Đăng xuất"
      onClick={() =>
        logout().catch(() => notify("Đăng xuất thất bại. Hãy thử lại."))
      }
    >
      <LogOut />
      <span>Đăng xuất</span>
    </button>
  );
  return (
    <>
      <aside>
        <Brand />
        <nav>
          {pages.map(([path, title, Icon]) => (
            <NavLink aria-label={title} title={title} end key={path} to={path}>
              <Icon />
              {title}
            </NavLink>
          ))}
        </nav>
        <ThemeToggle />
        {exit}
      </aside>
      <main>
        <header>
          <div>
            <h1>{pages[index][1]}</h1>
            <p className="date">
              <CalendarDays />
              {new Date().toLocaleDateString("vi-VN", { dateStyle: "full" })}
            </p>
          </div>
          {index !== 4 && (
            <button className="primary" onClick={() => edit({ kind })}>
              <Plus />
              Thêm {index === 2 ? "khách" : index === 3 ? "tài khoản" : "đơn"}
            </button>
          )}
        </header>
        {[a, b, c, d].some((q) => q.isError) ? (
          <button
            className="secondary"
            onClick={() => client.invalidateQueries({ queryKey: ["data"] })}
          >
            Không tải được dữ liệu. Thử lại
          </button>
        ) : a.data && b.data && c.data && d.data ? (
          <context.Provider
            value={{
              customers: a.data,
              credentials: b.data,
              orders: c.data,
              summary: d.data,
              edit,
              notify,
            }}
          >
            <section className="screen" key={loc.pathname}>
              <Routes>
                {pages.map(([path, , , Page]) => (
                  <Route key={path} path={path} element={<Page />} />
                ))}
              </Routes>
            </section>
            {editor && (
              <EditDialog editor={editor} close={() => edit(undefined)}>
                {toast}
              </EditDialog>
            )}
          </context.Provider>
        ) : (
          <Loading />
        )}
      </main>
      {!editor && toast}
    </>
  );
}
