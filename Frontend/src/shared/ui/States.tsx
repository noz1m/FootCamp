import type { ReactNode } from 'react';
import { AlertTriangle, Inbox } from 'lucide-react';
import { errorMessage } from '../api/errors';
import { Button } from './Button';

export function EmptyState({
  title,
  description,
  action,
  icon,
  image,
}: {
  title: string;
  description?: ReactNode;
  action?: ReactNode;
  icon?: ReactNode;
  image?: string;
}) {
  return (
    <div className="relative flex flex-col items-center justify-center gap-3 overflow-hidden rounded-[var(--radius-card)] border border-dashed border-rule bg-surface px-6 py-12 text-center">
      {image && (
        <>
          <img src={image} alt="" aria-hidden className="absolute inset-0 h-full w-full object-cover opacity-15" />
          <div aria-hidden className="absolute inset-0 bg-gradient-to-t from-[var(--surface)] via-[var(--surface)]/80 to-transparent" />
        </>
      )}
      <div className="relative z-10 rounded-full bg-surface-2 p-3 text-muted">{icon ?? <Inbox className="size-6" aria-hidden />}</div>
      <div className="relative z-10">
        <p className="font-semibold text-ink">{title}</p>
        {description && <p className="mt-1 text-sm text-muted">{description}</p>}
      </div>
      {action && <div className="relative z-10">{action}</div>}
    </div>
  );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 rounded-[var(--radius-card)] border border-[var(--status-danger)]/30 bg-[var(--status-danger-bg)] px-6 py-10 text-center">
      <AlertTriangle className="size-6 text-[var(--status-danger)]" aria-hidden />
      <p className="text-sm text-[var(--status-danger)]">{errorMessage(error)}</p>
      {onRetry && (
        <Button variant="outline" size="sm" onClick={onRetry}>
          Повторить
        </Button>
      )}
    </div>
  );
}

export function InlineError({ error }: { error: unknown }) {
  if (!error) return null;
  return (
    <p role="alert" className="rounded-lg border border-[var(--status-danger)]/30 bg-[var(--status-danger-bg)] px-3 py-2 text-sm text-[var(--status-danger)]">
      {errorMessage(error)}
    </p>
  );
}
