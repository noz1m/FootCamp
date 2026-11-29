/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useContext, useLayoutEffect, useMemo, useState, type ReactNode } from 'react';
import { writeCookie } from '../theme/theme';
import { currentLang } from './tr';
import { dictionaries, type DictKey, type Lang } from './dict';

interface I18nState {
  lang: Lang;
  setLang: (lang: Lang) => void;
  t: (key: DictKey) => string;
}

const I18nContext = createContext<I18nState | null>(null);

export function I18nProvider({ children }: { children: ReactNode }) {
  const [lang] = useState<Lang>(currentLang);

  useLayoutEffect(() => {
    document.documentElement.lang = lang; // <html lang="ru"> / lang="tg" (DS 7)
  }, [lang]);

  // Смена языка = перезагрузка: все строки (включая вычисленные при загрузке модулей) берутся на новом языке
  const setLang = useCallback(
    (next: Lang) => {
      if (next === lang) return;
      writeCookie('sh_lang', next);
      window.location.reload();
    },
    [lang],
  );

  const value = useMemo<I18nState>(() => ({ lang, setLang, t: (key) => dictionaries[lang][key] }), [lang, setLang]);
  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>;
}

export function useI18n() {
  const ctx = useContext(I18nContext);
  if (!ctx) throw new Error('useI18n must be used within I18nProvider');
  return ctx;
}
