export interface Customer {
  id: string;
  name: string;
  contact: string;
  note: string;
  createdAt: string;
}
export interface Credential {
  id: string;
  customerId: string;
  platform: string;
  username: string;
  password: string;
  note: string;
  updatedAt: string;
}
export const states = {
  "chua-lam": "Chưa làm",
  "dang-lam": "Đang làm",
  xong: "Đã xong",
  huy: "Đã huỷ",
};
export const payments = {
  "chua-thu": "Chưa thanh toán",
  "da-coc": "Đã cọc",
  "da-thu-du": "Đã thu đủ",
};
export interface Order {
  id: string;
  customerId: string;
  credentialId?: string;
  courseName: string;
  price: number;
  toolCost: number;
  otherCost: number;
  paidAmount: number;
  status: keyof typeof states;
  paymentStatus: keyof typeof payments;
  receivedDate: string;
  deadline: string;
  completedDate?: string;
  note: string;
}
export interface Month {
  month: string;
  revenue: number;
  tool: number;
  profit: number;
  paid: number;
  due: number;
  done: number;
}
export interface DashboardSummary {
  current: Month;
  allProfit: number;
  due: number;
  working: number;
  urgent: Order[];
  months: Month[];
}
export interface RecordsMap {
  customers: Customer;
  orders: Order;
  credentials: Credential;
}
export type Kind = keyof RecordsMap;
export type Data = { [K in Kind]: RecordsMap[K][] };
export interface Editor {
  kind: Kind;
  item?: RecordsMap[Kind];
  customerId?: string;
}
