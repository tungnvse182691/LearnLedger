import { request } from "./client";
export const auth = {
  me: () => request<{ authenticated: boolean }>("/auth/me"),
  login: (body: { username: string; password: string }) =>
    request("/auth/login", "POST", body),
  logout: () => request("/auth/logout", "POST"),
};
