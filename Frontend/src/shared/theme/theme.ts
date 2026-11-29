// Вселенные и подтемы (Design System, разделы 1–2). Тема = два атрибута на <html>.
export type Universe = 'sport' | 'esports';
export type Theme = 'football' | 'basketball' | 'volleyball' | 'tennis-grass' | 'tennis-clay' | 'cs2' | 'dota2';
/** Сегмент URL подтемы: tennis раскрывается в tennis-grass / tennis-clay через ?surface= */
export type ThemeSlug = 'football' | 'basketball' | 'volleyball' | 'tennis' | 'cs2' | 'dota2';
export type Surface = 'grass' | 'clay';

export const UNIVERSES: Universe[] = ['sport', 'esports'];
export const THEME_SLUGS: Record<Universe, ThemeSlug[]> = {
  sport: ['football', 'basketball', 'volleyball', 'tennis'],
  esports: ['cs2', 'dota2'],
};
export const DEFAULT_THEME: Record<Universe, Theme> = { sport: 'football', esports: 'cs2' };

const ALL_THEMES: Theme[] = ['football', 'basketball', 'volleyball', 'tennis-grass', 'tennis-clay', 'cs2', 'dota2'];

export const isUniverse = (v: unknown): v is Universe => v === 'sport' || v === 'esports';
export const isTheme = (v: unknown): v is Theme => ALL_THEMES.includes(v as Theme);

export const universeOf = (theme: Theme): Universe => (theme === 'cs2' || theme === 'dota2' ? 'esports' : 'sport');
export const slugOf = (theme: Theme): ThemeSlug => (theme.startsWith('tennis') ? 'tennis' : (theme as ThemeSlug));
export const surfaceOf = (theme: Theme): Surface | null =>
  theme === 'tennis-clay' ? 'clay' : theme === 'tennis-grass' ? 'grass' : null;

/** /sport/:slug?surface= → Theme, либо null для неизвестной подтемы */
export function themeFromRoute(universe: Universe, slug: string | undefined, surface: string | null): Theme | null {
  if (!slug || !THEME_SLUGS[universe].includes(slug as ThemeSlug)) return null;
  if (slug === 'tennis') return surface === 'clay' ? 'tennis-clay' : 'tennis-grass';
  return slug as Theme;
}

/** Путь внутри вселенной с сохранением подтемы: themePath('tennis-clay', '/venues') → /sport/tennis/venues?surface=clay */
export function themePath(theme: Theme, sub = '', query?: Record<string, string>): string {
  const params = new URLSearchParams(query);
  const surface = surfaceOf(theme);
  if (surface === 'clay') params.set('surface', 'clay');
  const qs = params.toString();
  return `/${universeOf(theme)}/${slugOf(theme)}${sub}${qs ? `?${qs}` : ''}`;
}

/** Понятное API имя игры/вида спорта для фильтров */
export const GAME_NAME: Partial<Record<Theme, string>> = { cs2: 'CS2', dota2: 'Dota 2' };
export const SPORT_NAME: Partial<Record<Theme, string>> = {
  football: 'football',
  basketball: 'basketball',
  volleyball: 'volleyball',
  'tennis-grass': 'tennis',
  'tennis-clay': 'tennis',
};

// ---------- cookie (гость, 365 дней) ----------
const YEAR = 60 * 60 * 24 * 365;

export function readCookie(name: string): string | null {
  if (typeof document === 'undefined') return null;
  const match = document.cookie.split('; ').find((c) => c.startsWith(`${name}=`));
  return match ? decodeURIComponent(match.slice(name.length + 1)) : null;
}

export function writeCookie(name: string, value: string) {
  document.cookie = `${name}=${encodeURIComponent(value)};path=/;max-age=${YEAR};samesite=lax`;
}

// ---------- светлая / тёмная (макет: тёмная по умолчанию; киберспорт всегда тёмный) ----------
export type Mode = 'dark' | 'light';
export const readSavedMode = (): Mode => (readCookie('sh_mode') === 'light' ? 'light' : 'dark');

export function applyMode(mode: Mode) {
  document.documentElement.dataset.mode = mode;
  writeCookie('sh_mode', mode);
  syncThemeColor();
}

function syncThemeColor() {
  const meta = document.querySelector('meta[name="theme-color"]');
  if (meta) meta.setAttribute('content', getComputedStyle(document.documentElement).getPropertyValue('--bg').trim() || '#0B0D0C');
}

export function readSavedChoice(): { universe: Universe; theme: Theme } | null {
  const universe = readCookie('sh_universe');
  const theme = readCookie('sh_theme');
  if (!isUniverse(universe)) return null;
  return { universe, theme: isTheme(theme) && universeOf(theme) === universe ? theme : DEFAULT_THEME[universe] };
}

/** Применяет тему: меняются ТОЛЬКО два атрибута на <html> (+ сохранение выбора). */
export function applyTheme(universe: Universe, theme: Theme, persist = true) {
  const root = document.documentElement;
  root.dataset.universe = universe;
  root.dataset.theme = theme;
  if (persist) {
    writeCookie('sh_universe', universe);
    writeCookie('sh_theme', theme);
  }
  syncThemeColor();
}

export const prefersReducedMotion = () =>
  typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
