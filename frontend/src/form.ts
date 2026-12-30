import { z } from "zod";
import { payments, states, type Editor } from "./types";
import { date } from "./ledger";
const cost = z.number().int().min(0).max(999999999999);
const fields = z.object({
  name: z.string().trim(),
  contact: z.string(),
  note: z.string(),
  customerId: z.string(),
  platform: z.string().trim(),
  username: z.string().trim(),
  password: z.string(),
  courseName: z.string().trim(),
  credentialId: z.string(),
  price: cost,
  toolCost: cost,
  otherCost: cost,
  paidAmount: cost,
  paymentStatus: z.enum(Object.keys(payments) as (keyof typeof payments)[]),
  status: z.enum(statesKeys()),
  deadline: z.string(),
  receivedDate: z.string(),
  completedDate: z.string(),
});
function statesKeys() {
  return Object.keys(states) as (keyof typeof states)[];
}
export type Fields = z.infer<typeof fields>;
export function collected(v: Fields) {
  if (v.paymentStatus === "chua-thu") return 0;
  return v.paymentStatus === "da-thu-du" ? v.price : v.paidAmount;
}
export function schema({ kind }: Editor) {
  return fields.superRefine((v, ctx) => {
    function check(key: keyof Fields) {
      if (!v[key])
        ctx.addIssue({
          code: "custom",
          path: [key],
          message: "Vui lòng điền đủ các trường bắt buộc.",
        });
    }
    if (kind === "customers" || v.customerId === "new") check("name");
    if (kind !== "customers") check("customerId");
    if (kind === "credentials") {
      check("username");
      check("password");
      check("platform");
    }
    if (kind === "orders") {
      check("courseName");
      check("deadline");
      check("receivedDate");
      if (
        v.paymentStatus === "da-coc" &&
        (v.paidAmount <= 0 || v.paidAmount >= v.price)
      )
        ctx.addIssue({
          code: "custom",
          path: ["paidAmount"],
          message: "Tiền cọc phải lớn hơn 0 và nhỏ hơn giá đơn.",
        });
      if (
        v.deadline < v.receivedDate ||
        (v.status === "xong" &&
          v.completedDate &&
          v.completedDate < v.receivedDate)
      )
        ctx.addIssue({
          code: "custom",
          path: ["deadline"],
          message: "Hạn chót và ngày xong phải từ ngày nhận trở đi.",
        });
    }
  });
}
export function defaults(e: Editor): Fields {
  return {
    name: "",
    contact: "",
    note: "",
    customerId: e.customerId || "",
    platform: "Coursera",
    username: "",
    password: "",
    courseName: "",
    credentialId: "",
    price: 0,
    toolCost: 0,
    otherCost: 0,
    paidAmount: 0,
    paymentStatus: "chua-thu",
    status: "chua-lam",
    deadline: date(7),
    receivedDate: date(),
    completedDate: "",
    ...e.item,
  };
}
