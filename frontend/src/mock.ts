import { http, HttpResponse } from "msw";
import { setupWorker } from "msw/browser";
import { seed } from "./seed";
import { sample } from "./sample";
import { summary } from "./ledger";
import type { Kind, RecordsMap } from "./types";
const db = seed();
let authenticated = sessionStorage.getItem("demo") === "1";
const denied = () => new HttpResponse(null, { status: 401 });
const missing = () => new HttpResponse(null, { status: 404 });
function session(value: boolean) {
  authenticated = value;
  sessionStorage.setItem("demo", value ? "1" : "0");
  return HttpResponse.json({ authenticated });
}
function crud(kind: Kind) {
  const path = "/api/" + kind;
  const rows: RecordsMap[Kind][] = db[kind];
  async function save(request: Request, id?: string) {
    if (!authenticated) return denied();
    const body = (await request.json()) as RecordsMap[Kind];
    const row = rows.find((r) => r.id === id);
    if (id && !row) return missing();
    const now = new Date().toISOString();
    const next = {
      ...body,
      id: id || crypto.randomUUID(),
      ...(kind === "credentials"
        ? { updatedAt: now }
        : kind === "customers" && !id
          ? { createdAt: now }
          : {}),
    };
    if (
      row &&
      "username" in row &&
      "username" in next &&
      row.customerId !== next.customerId
    ) {
      for (const order of db.orders)
        if (order.credentialId === id) order.credentialId = "";
    }
    if (row) Object.assign(row, next);
    else rows.unshift(next);
    return HttpResponse.json(next, { status: id ? 200 : 201 });
  }
  return [
    http.get(path, () => (authenticated ? HttpResponse.json(rows) : denied())),
    http.post(path, ({ request }) => save(request)),
    http.put(path + "/:id", ({ request, params }) =>
      save(request, String(params.id)),
    ),
    http.delete(path + "/:id", ({ params }) => {
      if (!authenticated) return denied();
      const index = rows.findIndex((r) => r.id === params.id);
      if (index < 0) return missing();
      if (kind === "customers") {
        for (const list of [db.orders, db.credentials])
          for (let i = list.length - 1; i >= 0; i--)
            if (list[i].customerId === params.id) list.splice(i, 1);
      }
      if (kind === "credentials")
        for (const o of db.orders)
          if (o.credentialId === params.id) o.credentialId = "";
      rows.splice(index, 1);
      return new HttpResponse(null, { status: 204 });
    }),
  ];
}
export const worker = setupWorker(
  http.post("/api/auth/login", async ({ request }) => {
    const body = (await request.json()) as typeof sample;
    return body.username === sample.username &&
      body.password === sample.password
      ? session(true)
      : denied();
  }),
  http.post("/api/auth/logout", () => session(false)),
  http.get("/api/auth/me", () => HttpResponse.json({ authenticated })),
  http.get("/api/customers/:id", ({ params }) => {
    const row = db.customers.find((c) => c.id === params.id);
    return !authenticated ? denied() : row ? HttpResponse.json(row) : missing();
  }),
  ...crud("customers"),
  ...crud("orders"),
  ...crud("credentials"),
  http.get("/api/dashboard/summary", () =>
    authenticated ? HttpResponse.json(summary(db.orders)) : denied(),
  ),
);
