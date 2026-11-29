import type { DictKey } from '@/shared/i18n/dict';
import { GAME_NAME, SPORT_NAME, themePath, universeOf, type Theme, type Universe } from '@/shared/theme/theme';

// Единая карта разделов (DS 1.5): одинаковые слоты, разные слова
export interface NavSlot {
  sub: string;
  label: DictKey;
  query?: Record<string, string>;
}

export const NAV_SLOTS: Record<Universe, NavSlot[]> = {
  sport: [
    { sub: '/venues', label: 'nav.sport.find' },
    { sub: '/map', label: 'nav.map' },
    { sub: '/meetings', label: 'nav.sport.play' },
    { sub: '/leagues', label: 'nav.sport.compete' },
    { sub: '/rankings', label: 'nav.sport.rank' },
  ],
  esports: [
    { sub: '/clubs', label: 'nav.esports.find' },
    { sub: '/map', label: 'nav.map' },
    { sub: '/lobbies', label: 'nav.esports.play' },
    { sub: '/tournaments', label: 'nav.esports.compete' },
    { sub: '/rankings', label: 'nav.esports.rank' },
  ],
};

/** Слот 1 «Найти место» — куда ведёт поиск из шапки */
export const FIND_SUB: Record<Universe, string> = { sport: '/venues', esports: '/clubs' };

/** Фильтры раздела для подтемы — передаются через query, страницы каталога уже читают их из URL */
export function slotQuery(theme: Theme, sub: string): Record<string, string> {
  const game = GAME_NAME[theme];
  if (universeOf(theme) === 'sport') {
    if (sub === '/venues') return { sport: SPORT_NAME[theme] ?? '' };
    if (sub === '/meetings') return { venueType: 'stadium' };
    if (sub === '/leagues') return { venueType: 'stadium', tournamentFormat: 'tournament' };
    return {};
  }
  if (!game) return {};
  if (sub === '/clubs' || sub === '/rankings') return { game };
  if (sub === '/lobbies') return { venueType: 'computer_club', game };
  if (sub === '/tournaments') return { venueType: 'computer_club', game, tournamentFormat: 'tournament' };
  return {};
}

export const slotPath = (theme: Theme, sub: string, extra?: Record<string, string>) =>
  themePath(theme, sub, { ...slotQuery(theme, sub), ...extra });
