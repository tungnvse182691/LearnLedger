export const base = import.meta.env.VITE_API_URL || "/api";
export async function request<T>(
  path: string,
  method = "GET",
  body?: unknown,
): Promise<T> {
  const r = await fetch(base + path, {
    method,
    credentials: "include",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!r.ok)
    throw new Error(
      r.status === 401
        ? "Tên đăng nhập hoặc mật khẩu không đúng."
        : "Không thể thực hiện. Hãy thử lại.",
    );
  return r.status === 204 ? (undefined as T) : await r.json();
}
