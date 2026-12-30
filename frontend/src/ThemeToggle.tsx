import { useState } from "react";
import { Moon, Sun } from "lucide-react";

export function ThemeToggle() {
  const [light, setLight] = useState(
    () => document.documentElement.dataset.theme === "light",
  );
  const label = light ? "Chế độ tối" : "Chế độ sáng";

  function toggle() {
    const next = light ? "dark" : "light";
    document.documentElement.dataset.theme = next;
    setLight(!light);
    try {
      localStorage.setItem("learnledger.theme", next);
    } catch {
      // The current page still supports switching when storage is disabled.
    }
  }
  return (
    <button
      type="button"
      className="theme-toggle"
      aria-label={label}
      title={label}
      onClick={toggle}
    >
      {light ? <Moon /> : <Sun />}
      <span>{label}</span>
    </button>
  );
}
