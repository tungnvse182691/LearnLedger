import type { DashboardSummary } from "../types";
import { request } from "./client";
export const dashboard = () => request<DashboardSummary>("/dashboard/summary");
