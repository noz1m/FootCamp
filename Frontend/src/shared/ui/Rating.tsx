import { Star } from 'lucide-react';
import { cn } from '../lib/cn';

export function Stars({ value, size = 'sm', className }: { value: number; size?: 'sm' | 'md'; className?: string }) {
  const icon = size === 'sm' ? 'size-4' : 'size-5';
  return (
    <span className={cn('inline-flex items-center gap-0.5', className)} aria-label={`Рейтинг ${value.toFixed(1)} из 5`}>
      {[1, 2, 3, 4, 5].map((n) => (
        <Star key={n} aria-hidden className={cn(icon, n <= Math.round(value) ? 'fill-amber-400 text-amber-400' : 'text-ink-300')} />
      ))}
    </span>
  );
}

export function StarInput({ value, onChange, label }: { value: number; onChange: (v: number) => void; label: string }) {
  return (
    <div role="radiogroup" aria-label={label} className="inline-flex gap-1">
      {[1, 2, 3, 4, 5].map((n) => (
        <button
          key={n}
          type="button"
          role="radio"
          aria-checked={value === n}
          aria-label={`${n} из 5`}
          onClick={() => onChange(n)}
          className="rounded p-0.5 hover:scale-110"
        >
          <Star className={cn('size-7', n <= value ? 'fill-amber-400 text-amber-400' : 'text-ink-300')} />
        </button>
      ))}
    </div>
  );
}
