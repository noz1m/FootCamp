import { format, formatDistanceToNow, isValid, parseISO } from 'date-fns';
import { ru } from 'date-fns/locale';

// Даты от API — в UTC (ISO с Z). Показываем в часовом поясе браузера пользователя.
const toDate = (value: string | Date) => (typeof value === 'string' ? parseISO(value) : value);

const safe = (value: string | Date | null | undefined, pattern: string) => {
  if (!value) return '—';
  const date = toDate(value);
  return isValid(date) ? format(date, pattern, { locale: ru }) : '—';
};

export const formatDate = (value: string | Date | null | undefined) => safe(value, 'd MMMM yyyy');
export const formatShortDate = (value: string | Date | null | undefined) => safe(value, 'd MMM');
export const formatDateTime = (value: string | Date | null | undefined) => safe(value, 'd MMM yyyy, HH:mm');
export const formatTime = (value: string | Date | null | undefined) => safe(value, 'HH:mm');
export const formatWeekday = (value: string | Date | null | undefined) => safe(value, 'EEEEEE, d MMM');

export function formatRelative(value: string | null | undefined) {
  if (!value) return '—';
  const date = parseISO(value);
  return isValid(date) ? formatDistanceToNow(date, { addSuffix: true, locale: ru }) : '—';
}

export function formatTimeRange(start: string, end: string) {
  return `${formatTime(start)}–${formatTime(end)}`;
}

const money = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 0 });

/** Сумма в сумах: 150 000 сум */
export const formatMoney = (value: number | null | undefined) =>
  value === null || value === undefined || !Number.isFinite(value) ? '—' : `${money.format(value)} сум`;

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
