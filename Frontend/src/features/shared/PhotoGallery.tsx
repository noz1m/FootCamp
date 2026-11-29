import { useState } from 'react';
import { ChevronLeft, ChevronRight, ImageOff } from 'lucide-react';
import { safeMediaUrl } from '@/shared/lib/url';
import { Modal } from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export function PhotoGallery({ photos, alt }: { photos: string[]; alt: string }) {
  const validPhotos = photos.map((p) => safeMediaUrl(p)).filter((p): p is string => Boolean(p));
  const [index, setIndex] = useState(0);
  const [lightbox, setLightbox] = useState(false);

  if (validPhotos.length === 0) {
    return (
      <div className="flex aspect-[16/9] w-full items-center justify-center rounded-2xl border border-ink-100 bg-ink-100 text-ink-500">
        <div className="flex flex-col items-center gap-2">
          <ImageOff className="size-8" aria-hidden />
          <span className="text-sm">{tr('Фотографии пока не добавлены')}</span>
        </div>
      </div>
    );
  }

  const safeIndex = Math.min(index, validPhotos.length - 1);
  const prev = () => setIndex((i) => (i - 1 + validPhotos.length) % validPhotos.length);
  const next = () => setIndex((i) => (i + 1) % validPhotos.length);

  return (
    <div className="space-y-3">
      <div className="group relative aspect-[16/9] overflow-hidden rounded-2xl border border-ink-100 bg-ink-100">
        <img
          src={validPhotos[safeIndex]}
          alt={tr('{0} — фото {1}', alt, safeIndex + 1)}
          onClick={() => setLightbox(true)}
          className="h-full w-full cursor-zoom-in object-cover transition-transform duration-300 group-hover:scale-[1.01]"
        />
        {validPhotos.length > 1 && (
          <>
            <button
              type="button"
              onClick={prev}
              aria-label={tr('Предыдущее фото')}
              className="absolute left-3 top-1/2 -translate-y-1/2 rounded-full bg-white/90 p-2 text-ink-900 shadow-card hover:bg-white"
            >
              <ChevronLeft className="size-5" />
            </button>
            <button
              type="button"
              onClick={next}
              aria-label={tr('Следующее фото')}
              className="absolute right-3 top-1/2 -translate-y-1/2 rounded-full bg-white/90 p-2 text-ink-900 shadow-card hover:bg-white"
            >
              <ChevronRight className="size-5" />
            </button>
            <span className="absolute bottom-3 right-3 rounded-full bg-ink/70 px-2.5 py-1 text-xs font-medium text-bg">
              {safeIndex + 1} / {validPhotos.length}
            </span>
          </>
        )}
      </div>

      {validPhotos.length > 1 && (
        <div className="flex gap-2 overflow-x-auto pb-1">
          {validPhotos.map((src, i) => (
            <button
              key={src + i}
              type="button"
              onClick={() => setIndex(i)}
              className={`relative h-16 w-24 shrink-0 overflow-hidden rounded-lg border-2 transition-all ${
                i === safeIndex ? 'border-brand-600' : 'border-transparent opacity-70 hover:opacity-100'
              }`}
            >
              <img src={src} alt={tr('{0} — миниатюра {1}', alt, i + 1)} loading="lazy" className="h-full w-full object-cover" />
            </button>
          ))}
        </div>
      )}

      <Modal open={lightbox} onClose={() => setLightbox(false)} title={`${alt} (${safeIndex + 1}/${validPhotos.length})`} size="lg">
        <div className="relative">
          <img src={validPhotos[safeIndex]} alt={alt} className="max-h-[70vh] w-full rounded-xl object-contain" />
          {validPhotos.length > 1 && (
            <div className="mt-3 flex justify-center gap-2">
              <button type="button" onClick={prev} className="rounded-lg border border-ink-200 px-3 py-1.5 text-sm hover:bg-ink-50">
                {tr('← Назад')}
              </button>
              <button type="button" onClick={next} className="rounded-lg border border-ink-200 px-3 py-1.5 text-sm hover:bg-ink-50">
                {tr('Вперёд →')}
              </button>
            </div>
          )}
        </div>
      </Modal>
    </div>
  );
}
