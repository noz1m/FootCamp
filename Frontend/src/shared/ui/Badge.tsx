import type { ReactNode } from 'react';
import { cn } from '../lib/cn';
import type { Label } from '../lib/labels';

const tones = {
  neutral: 'bg-[var(--status-neutral-bg)] text-[var(--status-neutral)]',
  success: 'bg-[var(--status-success-bg)] text-[var(--status-success)]',
  warning: 'bg-[var(--status-warning-bg)] text-[var(--status-warning)]',
  danger: 'bg-[var(--status-danger-bg)] text-[var(--status-danger)]',
  info: 'bg-[var(--status-info-bg)] text-[var(--status-info)]',
};

export function Badge({
  tone = 'neutral',
  dot,
  children,
  className,
}: {
  tone?: keyof typeof tones;
  dot?: boolean;
  children: ReactNode;
  className?: string;
}) {
  return (
    <span className={cn('inline-flex items-center gap-1.5 rounded-[var(--radius-chip)] px-2.5 py-0.5 text-xs font-semibold', tones[tone], className)}>
      {dot && <span className="size-1.5 rounded-full bg-current" aria-hidden />}
      {children}
    </span>
  );
}

export const StatusBadge = ({ label }: { label: Label }) => <Badge tone={label.tone}>{label.text}</Badge>;
