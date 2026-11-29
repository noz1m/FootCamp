import type { ReactNode } from 'react';
import { cn } from '../lib/cn';
import { useDocumentTitle } from '../hooks/useDocumentTitle';

export function Container({ className, children }: { className?: string; children: ReactNode }) {
  return <div className={cn('sh-container', className)}>{children}</div>;
}

export function PageHeader({
  title,
  eyebrow,
  subtitle,
  actions,
  documentTitle,
  variant = 'default',
  image,
}: {
  title: ReactNode;
  eyebrow?: ReactNode;
  subtitle?: ReactNode;
  actions?: ReactNode;
  documentTitle?: string;
  variant?: 'default' | 'compact';
  image?: string;
}) {
  useDocumentTitle(documentTitle ?? (typeof title === 'string' ? title : null));
  return (
    <div
      className={cn(
        'relative flex flex-col gap-4 py-6 sm:flex-row sm:items-end sm:justify-between',
        variant === 'compact' && 'page-head-compact',
        image && 'my-4 overflow-hidden rounded-[var(--radius-card)] border border-rule-soft px-6 py-8',
      )}
    >
      {image && (
        <>
          <img src={image} alt="" aria-hidden className="absolute inset-0 h-full w-full object-cover opacity-25" />
          <div aria-hidden className="absolute inset-0 bg-gradient-to-t from-[var(--bg)] via-[var(--bg)]/70 to-transparent" />
        </>
      )}
      <div className="relative z-10">
        {eyebrow && <p className="label mb-1.5 text-accent-ink">{eyebrow}</p>}
        <h1 className={cn('display text-ink', variant === 'compact' ? 'text-2xl sm:text-3xl' : 'text-2xl sm:text-4xl')}>
          {title}
        </h1>
        {subtitle && <p className="mt-1.5 text-sm text-muted">{subtitle}</p>}
      </div>
      {actions && <div className="relative z-10 flex flex-wrap gap-2">{actions}</div>}
    </div>
  );
}

export function Stat({ label, value, hint, icon }: { label: string; value: ReactNode; hint?: ReactNode; icon?: ReactNode }) {
  return (
    <div className="card p-4">
      <div className="flex items-center justify-between text-xs font-medium text-muted">
        <span className="label">{label}</span>
        {icon}
      </div>
      <p className="mono mt-2 text-2xl font-bold text-ink">{value}</p>
      {hint && <p className="mt-1 text-xs text-muted">{hint}</p>}
    </div>
  );
}
