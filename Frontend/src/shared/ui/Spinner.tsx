import { cn } from '../lib/cn';
import { tr } from '@/shared/i18n/tr';

const sizes = { sm: 'size-4 border-2', md: 'size-6 border-2', lg: 'size-10 border-[3px]' };

export function Spinner({ size = 'md', className }: { size?: keyof typeof sizes; className?: string }) {
  return (
    <span
      role="status"
      aria-label={tr('Загрузка')}
      className={cn('inline-block animate-spin rounded-[999px] border-current border-r-transparent', sizes[size], className)}
    />
  );
}

export function PageLoader({ label = tr('Загрузка…') }: { label?: string }) {
  return (
    <div className="flex min-h-[40vh] flex-col items-center justify-center gap-3 text-muted">
      <Spinner size="lg" className="text-primary" />
      <span className="text-sm">{label}</span>
    </div>
  );
}

export function Skeleton({ className }: { className?: string }) {
  return <div aria-hidden className={cn('animate-pulse rounded-lg bg-surface-2', className)} />;
}
