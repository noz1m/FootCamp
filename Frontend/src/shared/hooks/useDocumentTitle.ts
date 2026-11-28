import { useEffect } from 'react';

export function useDocumentTitle(title: string | null | undefined) {
  useEffect(() => {
    document.title = title ? `${title} · StadiumHub` : 'StadiumHub — бронирование спортивных площадок';
  }, [title]);
}
