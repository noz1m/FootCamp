import { format, formatDistanceToNow, isValid, parseISO } from 'date-fns';
import type { Locale } from 'date-fns';
import { ru } from 'date-fns/locale';
import { currentLang, tr } from '@/shared/i18n/tr';

// В date-fns нет таджикской локали — собираем её на основе русской (формат дат тот же), меняя названия и «назад/через».
const TG_MONTHS = ['январ', 'феврал', 'март', 'апрел', 'май', 'июн', 'июл', 'август', 'сентябр', 'октябр', 'ноябр', 'декабр'];
const TG_MONTHS_SHORT = ['янв', 'фев', 'мар', 'апр', 'май', 'июн', 'июл', 'авг', 'сен', 'окт', 'ноя', 'дек'];
const TG_DAYS = ['якшанбе', 'душанбе', 'сешанбе', 'чоршанбе', 'панҷшанбе', 'ҷумъа', 'шанбе'];
const TG_DAYS_SHORT = ['яш', 'дш', 'сш', 'чш', 'пш', 'ҷм', 'шб'];
const TG_DISTANCE: Record<string, string> = {
  lessThanXSeconds: 'камтар аз {n} сония',
  xSeconds: '{n} сония',
  halfAMinute: 'ним дақиқа',
  lessThanXMinutes: 'камтар аз {n} дақиқа',
  xMinutes: '{n} дақиқа',
  aboutXHours: 'тақрибан {n} соат',
  xHours: '{n} соат',
  xDays: '{n} рӯз',
  aboutXWeeks: 'тақрибан {n} ҳафта',
  xWeeks: '{n} ҳафта',
  aboutXMonths: 'тақрибан {n} моҳ',
  xMonths: '{n} моҳ',
  aboutXYears: 'тақрибан {n} сол',
  xYears: '{n} сол',
  overXYears: 'зиёда аз {n} сол',
  almostXYears: 'қариб {n} сол',
};

const tgLocale: Locale = {
  ...ru,
  code: 'tg',
  localize: {
    ...ru.localize,
    month: (i: number, opts?: { width?: string }) => (opts?.width === 'wide' ? TG_MONTHS : TG_MONTHS_SHORT)[i],
    day: (i: number, opts?: { width?: string }) => (opts?.width === 'wide' ? TG_DAYS : TG_DAYS_SHORT)[i],
  } as Locale['localize'],
  formatDistance: (token, count, options) => {
    const text = (TG_DISTANCE[token] ?? '{n}').replace('{n}', String(count));
    if (!options?.addSuffix) return text;
    return options.comparison && options.comparison > 0 ? `баъд аз ${text}` : `${text} пеш`;
  },
};

const locale = currentLang() === 'tg' ? tgLocale : ru;

// Даты от API — в UTC (ISO с Z). Показываем в часовом поясе браузера пользователя.
const toDate = (value: string | Date) => (typeof value === 'string' ? parseISO(value) : value);

const safe = (value: string | Date | null | undefined, pattern: string) => {
  if (!value) return '—';
  const date = toDate(value);
  return isValid(date) ? format(date, pattern, { locale }) : '—';
};

export const formatDate = (value: string | Date | null | undefined) => safe(value, 'd MMMM yyyy');
export const formatShortDate = (value: string | Date | null | undefined) => safe(value, 'd MMM');
export const formatDateTime = (value: string | Date | null | undefined) => safe(value, 'd MMM yyyy, HH:mm');
export const formatTime = (value: string | Date | null | undefined) => safe(value, 'HH:mm');
/** «5» и «дек.» — для дата-плашки */
export const formatDay = (value: string | Date | null | undefined) => safe(value, 'd');
export const formatMonthShort = (value: string | Date | null | undefined) => safe(value, 'MMM');
export const formatWeekday = (value: string | Date | null | undefined) => safe(value, 'EEEEEE, d MMM');
/** «воскресенье · 29 нояб.» — плашка даты в hero */
export const formatLongDay = (value: string | Date | null | undefined) => safe(value, 'EEEE · d MMM');

export function formatRelative(value: string | null | undefined) {
  if (!value) return '—';
  const date = parseISO(value);
  return isValid(date) ? formatDistanceToNow(date, { addSuffix: true, locale }) : '—';
}

export function formatTimeRange(start: string, end: string) {
  return `${formatTime(start)}–${formatTime(end)}`;
}

const money = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 0 });

/** Сумма в сумах: 150 000 сум */
export const formatMoney = (value: number | null | undefined) =>
  value === null || value === undefined || !Number.isFinite(value) ? '—' : tr('{0} сум', money.format(value));

export const formatNumber = (value: number | null | undefined, digits = 0) =>
  value === null || value === undefined || !Number.isFinite(value)
    ? '—'
    : new Intl.NumberFormat('ru-RU', { maximumFractionDigits: digits }).format(value);

export const formatPercent = (value: number | null | undefined) =>
  value === null || value === undefined ? '—' : `${formatNumber(value, 1)}%`;

/** YYYY-MM-DD в местном времени браузера (для параметров date= у API) */
export function toLocalDateParam(date: Date) {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, '0');
  const d = String(date.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

/** Склонение: plural(5, ['отзыв', 'отзыва', 'отзывов']) */
export function plural(n: number, forms: [string, string, string]) {
  const abs = Math.abs(n) % 100;
  const last = abs % 10;
  if (abs > 10 && abs < 20) return forms[2];
  if (last > 1 && last < 5) return forms[1];
  if (last === 1) return forms[0];
  return forms[2];
}

export const initials = (name: string | null | undefined) =>
  (name ?? '')
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((p) => p[0]?.toUpperCase())
    .join('') || '?';

const isSameDay = (a: Date, b: Date) => a.getFullYear() === b.getFullYear() && a.getMonth() === b.getMonth() && a.getDate() === b.getDate();

/** «Сегодня / Завтра / позже» в часовом поясе пользователя — для фильтров главной */
export function dayOf(iso: string): 'today' | 'tomorrow' | 'later' {
  const d = toDate(iso);
  const now = new Date();
  if (isSameDay(d, now)) return 'today';
  const tomorrow = new Date(now);
  tomorrow.setDate(now.getDate() + 1);
  return isSameDay(d, tomorrow) ? 'tomorrow' : 'later';
}
