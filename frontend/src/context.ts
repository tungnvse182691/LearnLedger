import { createContext, useContext } from "react";
import type { Data, Editor, DashboardSummary } from "./types";
export const context = createContext<
  | (Data & {
      summary: DashboardSummary;
      edit: (e: Editor) => void;
      notify: (s: string) => void;
    })
  | null
>(null);
export const useLedger = () => useContext(context)!;
export const matches = (q: string, ...values: string[]) =>
  values.join(" ").toLowerCase().includes(q.trim().toLowerCase());
