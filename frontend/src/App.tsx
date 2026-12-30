import { Navigate, useLocation, useNavigate } from "react-router-dom";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { auth } from "./api/auth";
import { Login } from "./Login";
import { Workspace } from "./Workspace";
import { Loading } from "./Loading";
export function App() {
  const client = useQueryClient(),
    navigate = useNavigate(),
    location = useLocation();
  const me = useQuery({ queryKey: ["me"], queryFn: auth.me });
  if (me.isPending) return <Loading />;
  if (me.isError)
    return (
      <button onClick={() => me.refetch()}>Không thể kết nối. Thử lại</button>
    );
  if (!me.data.authenticated)
    return location.pathname === "/dang-nhap" ? (
      <Login
        done={() => {
          client.setQueryData(["me"], { authenticated: true });
          navigate("/", { replace: true });
        }}
      />
    ) : (
      <Navigate to="/dang-nhap" replace />
    );
  return (
    <Workspace
      logout={async () => {
        await auth.logout();
        client.clear();
        navigate("/dang-nhap", { replace: true });
      }}
    />
  );
}
