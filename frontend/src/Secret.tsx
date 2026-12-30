import { useState, useEffect } from "react";
import { Eye, EyeOff } from "lucide-react";
import type { UseFormRegisterReturn } from "react-hook-form";
export function Secret({
  value,
  field,
}: {
  value?: string;
  field?: UseFormRegisterReturn;
}) {
  const [visible, show] = useState(false);
  useEffect(() => {
    if (visible) {
      const timer = setTimeout(() => show(false), 15000);
      return () => clearTimeout(timer);
    }
  }, [visible]);
  return (
    <div className="secret">
      {field ? (
        <input
          aria-label="Mật khẩu"
          autoComplete="off"
          type={visible ? "text" : "password"}
          {...field}
        />
      ) : (
        <span>{visible ? value : "••••••••"}</span>
      )}
      <button
        type="button"
        aria-label={visible ? "Ẩn mật khẩu" : "Hiện mật khẩu"}
        onClick={() => show(!visible)}
      >
        {visible ? <EyeOff /> : <Eye />}
      </button>
    </div>
  );
}
