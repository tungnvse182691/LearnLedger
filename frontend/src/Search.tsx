import { Search as Icon } from "lucide-react";
import { useEffect, useRef } from "react";
import { useLocation } from "react-router-dom";
export function Search({
  q,
  set,
  placeholder,
}: {
  q: string;
  set: (v: string) => void;
  placeholder: string;
}) {
  const input = useRef<HTMLInputElement>(null);
  const shortcut = ["/don-hang", "/khach-hang"].includes(
    useLocation().pathname,
  );
  useEffect(() => {
    if (!shortcut) return;
    function focusSearch(e: KeyboardEvent) {
      if (
        e.key !== "/" ||
        e.ctrlKey ||
        e.altKey ||
        e.metaKey ||
        e.isComposing ||
        e.defaultPrevented ||
        document.querySelector("dialog[open]")
      )
        return;
      if (
        e.target instanceof HTMLElement &&
        (e.target.isContentEditable ||
          e.target.closest("input,textarea,select"))
      )
        return;
      e.preventDefault();
      input.current?.focus();
    }
    window.addEventListener("keydown", focusSearch);
    return () => window.removeEventListener("keydown", focusSearch);
  }, [shortcut]);
  return (
    <div className="search">
      <Icon />
      <input
        ref={input}
        type="search"
        aria-label="Tìm kiếm"
        aria-keyshortcuts={shortcut ? "/" : undefined}
        placeholder={placeholder}
        value={q}
        onChange={(e) => set(e.target.value)}
      />
      {shortcut && !q && <kbd aria-hidden="true">/</kbd>}
    </div>
  );
}
