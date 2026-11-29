import { useEffect } from 'react';
import { tr } from '@/shared/i18n/tr';

export function useDocumentTitle(title: string | null | undefined) {
  useEffect(() => {
    document.title = title ? `${title} · StadiumHub` : tr('StadiumHub — бронирование спортивных площадок');
  }, [title]);
}
