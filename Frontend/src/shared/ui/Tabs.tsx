import { cn } from '../lib/cn';

interface TabsProps<T extends string> {
  value: T;
  onChange: (value: T) => void;
  items: { value: T; label: string; count?: number }[];
  className?: string;
}

export function Tabs<T extends string>({ value, onChange, items, className }: TabsProps<T>) {
  return (
    <div role="tablist" className={cn('flex gap-1 overflow-x-auto border-b border-ink-200', className)}>
      {items.map((item) => (
        <button
          key={item.value}
          role="tab"
          type="button"
          aria-selected={item.value === value}
          onClick={() => onChange(item.value)}
          className={cn(
            '-mb-px whitespace-nowrap border-b-2 px-3.5 py-2.5 text-sm font-semibold transition-colors cursor-pointer',
            item.value === value ? 'border-brand-600 text-brand-700' : 'border-transparent text-ink-500 hover:text-ink-900',
          )}
        >
          {item.label}
          {item.count !== undefined && <span className="ml-1.5 rounded-full bg-ink-100 px-1.5 text-xs text-ink-700">{item.count}</span>}
        </button>
      ))}
    </div>
  );
}
