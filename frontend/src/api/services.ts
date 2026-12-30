import type { RecordsMap, Kind } from "../types";
import { request } from "./client";
function resource<K extends Kind>(kind: K) {
  const path = "/" + kind;
  return {
    list: () => request<RecordsMap[K][]>(path),
    save: (body: Partial<RecordsMap[K]>) =>
      request<RecordsMap[K]>(
        path + (body.id ? "/" + body.id : ""),
        body.id ? "PUT" : "POST",
        body,
      ),
    remove: (id: string) => request(path + "/" + id, "DELETE"),
  };
}
export const services = {
  customers: {
    ...resource("customers"),
    get: (id: string) => request<RecordsMap["customers"]>("/customers/" + id),
  },
  credentials: resource("credentials"),
  orders: resource("orders"),
};
