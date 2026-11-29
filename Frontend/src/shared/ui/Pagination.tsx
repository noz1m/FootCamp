import { ChevronLeft, ChevronRight } from 'lucide-react';
import { cn } from '../lib/cn';

interface PaginationProps {
  page: number;
  totalPages: number;
  onChange: (page: number) => void;
  className?: string;
}

function pages(current: number, total: number): (number | '…')[] {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);
  const result: (number | '…')[] = [1];
  const start = Math.max(2, current - 1);
  const end = Math.min(total - 1, current + 1);
  if (start > 2) result.push('…');
  for (let p = start; p <= end; p++) result.push(p);
  if (end < total - 1) result.push('…');
  result.push(total);
  return result;
}

export function Pagination({ page, totalPages, onChange, className }: PaginationProps) {
  if (totalPages <= 1) return null;
  const item = 'flex size-9 items-center justify-center rounded-xl text-sm font-semibold cursor-pointer transition-colors';
  return (
    <nav aria-label="Страницы" className={cn('flex items-center justify-center gap-1', className)}>
      <button type="button" className={cn(item, 'hover:bg-ink-100 disabled:opacity-40')} disabled={page <= 1} onClick={() => onChange(page - 1)} aria-label="Предыдущая страница">
        <ChevronLeft className="size-4" />
      </button>
      {pages(page, totalPages).map((p, i) =>
        p === '…' ? (
          <span key={`gap-${i}`} className="px-1 text-ink-500">
            …
          </span>
        ) : (
          <button
            type="button"
            key={p}
            onClick={() => onChange(p)}
            aria-current={p === page ? 'page' : undefined}
            className={cn(item, p === page ? 'bg-[#3DDC84] text-[#07090C]' : 'text-ink-700 hover:bg-ink-100')}
          >
            {p}
          </button>
        ),
      )}
      <button type="button" className={cn(item, 'hover:bg-ink-100 disabled:opacity-40')} disabled={page >= totalPages} onClick={() => onChange(page + 1)} aria-label="Следующая страница">
        <ChevronRight className="size-4" />
      </button>
    </nav>
  );
}
