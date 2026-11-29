import { useLocation } from 'react-router';
import { themeFromRoute, type Theme } from './theme';
import { useTheme } from './ThemeProvider';

const UNIVERSE_PATH = /^\/(sport|esports)\/([^/?#]+)/;

/** Тема, которую диктует URL (приоритет №1), либо null — если маршрут вне вселенной. */
export function themeFromLocation(pathname: string, search: string): Theme | null {
  const m = pathname.match(UNIVERSE_PATH);
  if (m) return themeFromRoute(m[1] as 'sport' | 'esports', m[2], new URLSearchParams(search).get('surface'));
  return null;
}

/** Текущая тема: из URL, а для страниц вне вселенной (профиль, детали) — сохранённая. */
export function useRouteTheme(): Theme {
  const { pathname, search } = useLocation();
  const { theme } = useTheme();
  return themeFromLocation(pathname, search) ?? theme;
}

/** Хвост пути после /:universe/:slug — чтобы смена подтемы оставляла пользователя в том же разделе */
export function useUniverseSubpath(): string {
  const { pathname } = useLocation();
  const m = pathname.match(UNIVERSE_PATH);
  return m ? pathname.slice(m[0].length) : '';
}
