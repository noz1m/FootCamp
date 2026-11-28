import type { ReactNode } from 'react';
import { cn } from '../lib/cn';
import type { Label } from '../lib/labels';

const tones = {
  neutral: 'bg-ink-100 text-ink-700',
  success: 'bg-brand-50 text-brand-700',
  warning: 'bg-amber-50 text-amber-700',
  danger: 'bg-red-50 text-red-700',
  info: 'bg-sky-50 text-sky-700',
};

export function Badge({ tone = 'neutral', children, className }: { tone?: keyof typeof tones; children: ReactNode; className?: string }) {
  return (
    <span className={cn('inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium', tones[tone], className)}>
      {children}
    </span>
  );
}

export const StatusBadge = ({ label }: { label: Label }) => <Badge tone={label.tone}>{label.text}</Badge>;
