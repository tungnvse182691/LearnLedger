import {
  useEffect,
  useRef,
  useState,
  type MouseEvent,
  type ReactNode,
} from "react";
import { CopyLogin } from "./CopyCredential";
import { Trash2, X } from "lucide-react";
import { useQueryClient } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { states, payments, type Editor } from "./types";
import { collected, schema, defaults, type Fields } from "./form";
import { number, outstanding, date } from "./ledger";
import { services } from "./api/services";
import { Secret } from "./Secret";
import { MoneyInput } from "./MoneyInput";
import { useLedger } from "./context";
const names = {
  customers: "khách hàng",
  orders: "đơn hàng",
  credentials: "tài khoản",
};
function onBackdrop(e: MouseEvent<HTMLDialogElement>) {
  if (e.target !== e.currentTarget) return false;
  const { left, right, top, bottom } = e.currentTarget.getBoundingClientRect();
  return (
    e.clientX < left ||
    e.clientX >= right ||
    e.clientY < top ||
    e.clientY >= bottom
  );
}

export function EditDialog({
  editor,
  close,
  children,
}: {
  editor: Editor;
  close: () => void;
  children: ReactNode;
}) {
  const { kind, item } = editor;
  const client = useQueryClient();
  const { customers, credentials, notify } = useLedger();
  const dialog = useRef<HTMLDialogElement>(null);
  const startedOutside = useRef(false);
  useEffect(() => {
    const el = dialog.current!;
    el.showModal();
    return () => el.close();
  }, []);
  const [confirm, ask] = useState(false),
    [error, fail] = useState(""),
    [busy, lock] = useState(false);
  const {
    register,
    clearErrors,
    watch,
    setValue,
    handleSubmit,
    formState: { errors },
  } = useForm<Fields>({
    defaultValues: defaults(editor),
    resolver: zodResolver(schema(editor)),
  });
  const v = watch(),
    paidAmount = collected(v),
    gain = v.price - v.toolCost - v.otherCost;
  const selectedAccount = v.credentialId
    ? credentials.find(
        (c) => c.id === v.credentialId && c.customerId === v.customerId,
      )
    : undefined;
  async function persist(values?: Fields) {
    lock(true);
    fail("");
    try {
      const id = item?.id;
      if (!values && id) await services[kind].remove(id);
      else if (values) {
        const {
          name,
          contact,
          note,
          platform,
          username,
          password,
          price,
          paymentStatus,
          toolCost,
          otherCost,
          courseName,
          status,
          deadline,
          receivedDate,
          completedDate,
          credentialId,
        } = values;
        let { customerId } = values;
        if (customerId === "new") {
          const customer = await services.customers.save({
            name,
            contact,
            note: "",
          });
          customerId = customer.id;
          setValue("customerId", customerId);
          await client.invalidateQueries({ queryKey: ["data", "customers"] });
        }
        if (kind === "customers")
          await services.customers.save({ ...item, id, name, contact, note });
        if (kind === "credentials")
          await services.credentials.save({
            id,
            customerId,
            note,
            platform,
            username,
            password,
          });
        if (kind === "orders")
          await services.orders.save({
            id,
            note,
            customerId,
            price,
            paidAmount: collected(values),
            toolCost,
            otherCost,
            courseName,
            status,
            deadline,
            receivedDate,
            credentialId,
            paymentStatus,
            completedDate: status === "xong" ? completedDate || date() : "",
          });
      }
      await client.invalidateQueries({ queryKey: ["data"] });
      notify(values ? "Đã lưu " + names[kind] : "Đã xoá " + names[kind]);
      close();
    } catch {
      fail("Không thể cập nhật. Vui lòng thử lại.");
      lock(false);
    }
  }
  return (
    <dialog
      ref={dialog}
      aria-labelledby="title"
      onPointerDown={(e) => {
        startedOutside.current = !busy && onBackdrop(e);
      }}
      onClick={(e) => {
        if (!busy && startedOutside.current && onBackdrop(e)) close();
        startedOutside.current = false;
      }}
      onCancel={(e) => {
        e.preventDefault();
        if (!busy) close();
      }}
    >
      <form onSubmit={handleSubmit((v) => persist(v))} noValidate>
        <div className="between">
          <h2 id="title">
            {confirm ? "Xoá " : item ? "Sửa " : "Thêm "}
            {names[kind]}
          </h2>
          <button
            type="button"
            disabled={busy}
            aria-label="Đóng"
            onClick={close}
          >
            <X />
          </button>
        </div>
        {confirm ? (
          <p>
            Bạn có chắc muốn xoá {names[kind]} này
            {kind === "customers"
              ? " cùng tất cả đơn hàng và tài khoản liên quan"
              : ""}
            ?
          </p>
        ) : (
          <div className="fields">
            {kind !== "customers" && (
              <label className="wide">
                Khách hàng *
                <select
                  {...register("customerId", {
                    onChange: () => setValue("credentialId", ""),
                  })}
                >
                  <option value="">Chọn khách hàng</option>
                  <option value="new">+ Tạo nhanh khách mới</option>
                  {customers.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </label>
            )}
            {(kind === "customers" || v.customerId === "new") && (
              <>
                <label>
                  Tên khách *<input {...register("name")} />
                </label>
                <label>
                  Liên hệ
                  <input {...register("contact")} />
                </label>
              </>
            )}
            {kind === "credentials" && (
              <>
                <label>
                  Nền tảng *<input {...register("platform")} />
                </label>
                <label>
                  Tên đăng nhập *
                  <input {...register("username")} autoComplete="off" />
                </label>
                <div className="wide">
                  Mật khẩu *<Secret field={register("password")} />
                </div>
                <CopyLogin account={v} />
              </>
            )}
            {kind === "orders" && (
              <>
                <label>
                  Tên môn *<input {...register("courseName")} />
                </label>
                <label>
                  Tài khoản
                  <select {...register("credentialId")}>
                    <option value="">Không gắn tài khoản</option>
                    {credentials
                      .filter((a) => a.customerId === v.customerId)
                      .map((a) => (
                        <option key={a.id} value={a.id}>
                          {a.username}
                        </option>
                      ))}
                  </select>
                </label>
                {selectedAccount && <CopyLogin account={selectedAccount} />}
                {(
                  [
                    ["price", "Giá"],
                    ["toolCost", "Tiền tool"],
                    ["otherCost", "Chi phí khác"],
                  ] as const
                ).map(([k, l]) => (
                  <MoneyInput
                    key={k}
                    label={l}
                    value={v[k]}
                    set={(n) => {
                      setValue(k, n);
                      if (k === "price") clearErrors("paidAmount");
                    }}
                  />
                ))}
                <label>
                  Thanh toán
                  <select
                    {...register("paymentStatus", {
                      onChange: () => {
                        setValue("paidAmount", 0);
                        clearErrors("paidAmount");
                      },
                    })}
                  >
                    {Object.entries(payments).map(([k, t]) => (
                      <option key={k} value={k}>
                        {t}
                      </option>
                    ))}
                  </select>
                </label>
                <MoneyInput
                  label="Đã thu"
                  value={paidAmount}
                  disabled={v.paymentStatus !== "da-coc"}
                  set={(n) =>
                    setValue("paidAmount", n, {
                      shouldValidate: !!errors.paidAmount,
                    })
                  }
                />
                <label>
                  Trạng thái
                  <select {...register("status")}>
                    {Object.entries(states).map(([k, t]) => (
                      <option key={k} value={k}>
                        {t}
                      </option>
                    ))}
                  </select>
                </label>
                <div className="wide calc">
                  Giá {number(v.price)} − Tool {number(v.toolCost)} − Khác{" "}
                  {number(v.otherCost)} ={" "}
                  <b className={gain < 0 ? "bad" : "good"}>
                    Lãi {number(gain)}
                  </b>
                  {paidAmount <= v.price && (
                    <div>
                      Chưa thu{" "}
                      {number(outstanding({ price: v.price, paidAmount }))}đ
                    </div>
                  )}
                </div>
                <label>
                  Ngày nhận *<input type="date" {...register("receivedDate")} />
                </label>
                <label>
                  Hạn chót *<input type="date" {...register("deadline")} />
                </label>
                {v.status === "xong" && (
                  <label>
                    Ngày hoàn thành
                    <input type="date" {...register("completedDate")} />
                  </label>
                )}
              </>
            )}
            <label className="wide">
              Ghi chú
              <textarea rows={2} {...register("note")} />
            </label>
          </div>
        )}
        {(error || (!confirm && Object.keys(errors).length > 0)) && (
          <p role="alert">{error || Object.values(errors)[0]?.message}</p>
        )}
        <footer>
          {item && !confirm && (
            <button
              className="bad"
              type="button"
              disabled={busy}
              onClick={() => ask(true)}
            >
              <Trash2 />
              Xoá
            </button>
          )}
          <button
            type="button"
            disabled={busy}
            onClick={() => (confirm ? ask(false) : close())}
          >
            Huỷ
          </button>
          {confirm ? (
            <button
              key="delete"
              type="button"
              className="danger"
              disabled={busy}
              onClick={() => persist()}
            >
              Xác nhận xoá
            </button>
          ) : (
            <button key="save" className="primary" disabled={busy}>
              {busy ? "Đang lưu…" : "Lưu"}
            </button>
          )}
        </footer>
      </form>
      {children}
    </dialog>
  );
}
