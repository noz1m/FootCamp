// Тематические фото-заглушки (public/img/venues, Unsplash License — см. public/img/CREDITS.md).
// Показываются, только когда у объекта нет своих фотографий, и помечаются как «фото для примера».
import type { Theme } from '@/shared/theme/theme';
import { safeMediaUrl } from './url';

export type PhotoKind = 'football' | 'basketball' | 'volleyball' | 'tennis' | 'esports';

const COUNT: Record<PhotoKind, number> = { football: 8, basketball: 7, volleyball: 3, tennis: 7, esports: 8 };

// волейбольные фото пришли из макета (public/img/design), остальные — public/img/venues
const VOLLEYBALL: readonly string[] = ['/img/design/volleyball-1.jpg', '/img/design/volleyball-2.jpg', '/img/design/volleyball-hero.jpg'];
const photoPath = (kind: PhotoKind, n: number) => (kind === 'volleyball' ? (VOLLEYBALL[n - 1] ?? '/img/design/volleyball-1.jpg') : `/img/venues/${kind}-${n}.webp`);

/** Стабильный хеш строки → одно и то же фото для одного объекта при каждом рендере */
function hash(seed: string): number {
  let h = 2166136261;
  for (let i = 0; i < seed.length; i++) h = Math.imul(h ^ seed.charCodeAt(i), 16777619);
  return h >>> 0;
}

/** Вид фото по типу объекта / виду спорта / игре */
export function photoKindOf(v: { venueType?: string | null; sportTypeName?: string | null; gameName?: string | null }): PhotoKind {
  if (v.venueType === 'computer_club' || v.gameName) return 'esports';
  const sport = v.sportTypeName?.toLowerCase() ?? '';
  if (sport.includes('basket')) return 'basketball';
  if (sport.includes('volley')) return 'volleyball';
  if (sport.includes('tennis')) return 'tennis';
  return 'football';
}

export function placeholderPhoto(kind: PhotoKind, seed: string, offset = 0): string {
  return photoPath(kind, ((hash(seed) + offset) % COUNT[kind]) + 1);
}

/** Набор разных заглушек для галереи */
export function placeholderGallery(kind: PhotoKind, seed: string, count = 3): string[] {
  return Array.from({ length: Math.min(count, COUNT[kind]) }, (_, i) => placeholderPhoto(kind, seed, i));
}

export interface Cover {
  src: string;
  /** true — это заглушка, а не фото объекта */
  sample: boolean;
}

/** Обложка объекта: первое собственное фото либо тематическая заглушка */
export function venueCover(v: {
  id: string;
  photoUrls?: string[] | null;
  venueType?: string | null;
  sportTypeName?: string | null;
  gameName?: string | null;
}): Cover {
  const own = safeMediaUrl(v.photoUrls?.[0]);
  return own ? { src: own, sample: false } : { src: placeholderPhoto(photoKindOf(v), v.id), sample: true };
}

/** Фото для баннеров страниц — по текущей подтеме */
const THEME_PHOTO: Record<Theme, string> = {
  football: photoPath('football', 1),
  basketball: photoPath('basketball', 1),
  volleyball: photoPath('volleyball', 1),
  'tennis-grass': photoPath('tennis', 1),
  'tennis-clay': photoPath('tennis', 2),
  cs2: photoPath('esports', 1),
  dota2: photoPath('esports', 4),
};

/** Большие фото для hero главной (из макета) */
const HERO_PHOTO: Record<Theme, { src: string; position: string }> = {
  football: { src: '/img/design/football-hero.jpg', position: 'center 60%' },
  basketball: { src: '/img/design/basketball-hero.jpg', position: '70% 30%' },
  volleyball: { src: '/img/design/volleyball-hero.jpg', position: 'center 40%' },
  'tennis-grass': { src: '/img/design/tennis-grass-hero.jpg', position: '70% center' },
  'tennis-clay': { src: '/img/design/tennis-clay-hero.jpg', position: 'center' },
  cs2: { src: '/img/design/esports-hero.jpg', position: 'center 40%' },
  dota2: { src: '/img/design/esports-gate.jpg', position: '60% center' },
};

export const heroPhoto = (theme: Theme) => HERO_PHOTO[theme];

export const themePhoto = (theme: Theme) => THEME_PHOTO[theme];

export const themePhotoKind = (theme: Theme): PhotoKind =>
  theme === 'cs2' || theme === 'dota2' ? 'esports' : theme.startsWith('tennis') ? 'tennis' : (theme as PhotoKind);
