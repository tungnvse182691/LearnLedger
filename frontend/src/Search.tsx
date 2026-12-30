import { Search as Icon } from "lucide-react";
export function Search({
  q,
  set,
  placeholder,
}: {
  q: string;
  set: (v: string) => void;
  placeholder: string;
}) {
  return (
    <div className="search">
      <Icon />
      <input
        type="search"
        aria-label="Tìm kiếm"
        placeholder={placeholder}
        value={q}
        onChange={(e) => set(e.target.value)}
      />
    </div>
  );
}
