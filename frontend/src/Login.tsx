import { ThemeToggle } from "./ThemeToggle";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { Brand } from "./Brand";
import { Secret } from "./Secret";
import { auth } from "./api/auth";
import { sample } from "./sample";
const schema = z.object({
  username: z.string().trim().min(1),
  password: z.string().min(1),
});
export function Login({ done }: { done: () => void }) {
  const { register, handleSubmit, formState } = useForm({
    resolver: zodResolver(schema),
  });
  const login = useMutation({ mutationFn: auth.login, onSuccess: done });
  return (
    <div className="login">
      <form className="card" onSubmit={handleSubmit((v) => login.mutate(v))}>
        <Brand />
        <p className="tag">LEARNING, ACCOUNTED FOR</p>
        <div className="login-heading">
          <h1>Đăng nhập</h1>
          <ThemeToggle />
        </div>
        <label>
          Tên đăng nhập
          <input autoComplete="username" {...register("username")} />
        </label>
        <div>
          Mật khẩu
          <Secret field={register("password")} />
        </div>
        {(login.isError || Object.keys(formState.errors).length > 0) && (
          <p role="alert">
            {login.isError
              ? "Tên đăng nhập hoặc mật khẩu không đúng. Vui lòng thử lại."
              : "Vui lòng nhập đủ thông tin."}
          </p>
        )}
        <button className="primary" disabled={login.isPending}>
          {login.isPending ? "Đang đăng nhập…" : "Đăng nhập"}
        </button>
        <button
          disabled={login.isPending}
          type="button"
          className="secondary"
          onClick={() => login.mutate(sample)}
        >
          Đăng nhập bằng tài khoản mẫu
        </button>
      </form>
    </div>
  );
}
