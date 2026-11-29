import { Star } from 'lucide-react';
import { cn } from '../lib/cn';
import { tr } from '@/shared/i18n/tr';

export function Stars({ value, size = 'sm', className }: { value: number; size?: 'sm' | 'md'; className?: string }) {
  const icon = size === 'sm' ? 'size-4' : 'size-5';
  return (
    <span className={cn('inline-flex items-center gap-0.5', className)} aria-label={tr('Рейтинг {0} из 5', value.toFixed(1))}>
      {[1, 2, 3, 4, 5].map((n) => (
        <Star key={n} aria-hidden className={cn(icon, n <= Math.round(value) ? 'fill-warning text-warning' : 'text-rule')} />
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
          aria-label={tr('{0} из 5', n)}
          onClick={() => onChange(n)}
          className="flex size-11 items-center justify-center rounded hover:scale-110"
        >
          <Star className={cn('size-7', n <= value ? 'fill-warning text-warning' : 'text-rule')} />
        </button>
      ))}
    </div>
  );
}
