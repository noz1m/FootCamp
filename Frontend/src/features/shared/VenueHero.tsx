import type { ReactNode } from 'react';
import { tr } from '@/shared/i18n/tr';
import type { Cover } from '@/shared/lib/photos';

/** Шапка страницы объекта: обложка во всю ширину, название и ключевые факты поверх фото */
export function VenueHero({
  cover,
  eyebrow,
  title,
  facts,
  actions,
}: {
  cover: Cover;
  /** чипы над заголовком (вид спорта, скидка, VIP…) */
  eyebrow?: ReactNode;
  title: string;
  /** строка фактов: адрес, рейтинг, вместимость */
  facts: ReactNode;
  actions?: ReactNode;
}) {
  return (
    <header className="page-banner venue-hero">
      <img src={cover.src} alt="" aria-hidden className="page-banner-img" />
      {cover.sample && <span className="sample-tag !bottom-auto !top-4">{tr('Фото для примера')}</span>}
      <div className="relative flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
        <div className="min-w-0 max-w-3xl">
          {eyebrow && <div className="mb-4 flex flex-wrap gap-2">{eyebrow}</div>}
          <h1 className="display page-title !text-[clamp(38px,5.4vw,72px)]">{title}</h1>
          <div className="mt-4 flex flex-wrap items-center gap-x-5 gap-y-2 text-[15px] opacity-90">{facts}</div>
        </div>
        {actions && <div className="page-banner-actions">{actions}</div>}
      </div>
    </header>
  );
}
