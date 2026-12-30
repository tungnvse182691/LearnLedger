import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import "@fontsource/be-vietnam-pro/400.css";
import "@fontsource/be-vietnam-pro/500.css";
import "@fontsource/be-vietnam-pro/600.css";
import "@fontsource/be-vietnam-pro/700.css";
import "./style.css";
import "./login.css";
import "./details.css";
import "./responsive.css";
import { App } from "./App";
const client = new QueryClient({
  defaultOptions: { queries: { retry: 1, staleTime: 30000 } },
});
const root = createRoot(document.getElementById("root")!);
async function start() {
  if (!import.meta.env.VITE_API_URL) {
    const { worker } = await import("./mock");
    await worker.start({ quiet: true, onUnhandledFrame: "bypass" });
  }
  root.render(
    <QueryClientProvider client={client}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </QueryClientProvider>,
  );
}
start().catch(() =>
  root.render(
    <button onClick={() => location.reload()}>
      Không thể khởi động. Thử lại
    </button>,
  ),
);
