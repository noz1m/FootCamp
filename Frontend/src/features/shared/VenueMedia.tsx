import type { ReactNode } from 'react';
import { tr } from '@/shared/i18n/tr';
import { cn } from '@/shared/lib/cn';
import type { Cover } from '@/shared/lib/photos';

/** Фото объекта (или тематическая заглушка с честной пометкой «фото для примера») */
export function VenueMedia({ cover, className, children, eager }: { cover: Cover; className?: string; children?: ReactNode; eager?: boolean }) {
  return (
    <div className={cn('media', className)}>
      <img src={cover.src} alt="" loading={eager ? 'eager' : 'lazy'} decoding="async" />
      {cover.sample && <span className="sample-tag">{tr('Фото для примера')}</span>}
      {children}
    </div>
  );
}
