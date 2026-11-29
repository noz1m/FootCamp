import type { Lang } from './dict';
import { tg } from './tg';

// Язык фиксируется при загрузке страницы (cookie sh_lang). Смена языка перезагружает страницу —
// поэтому строки, вычисленные на уровне модулей (подписи статусов, сообщения валидации), тоже переводятся.
function readLang(): Lang {
  if (typeof document === 'undefined') return 'ru';
  return /(?:^|; )sh_lang=tg(?:;|$)/.test(document.cookie) ? 'tg' : 'ru';
}

const lang: Lang = readLang();

export const currentLang = (): Lang => lang;

/**
 * Перевод строки интерфейса. Ключ — исходный русский текст; подстановки — {0}, {1}…
 * tr('Удалить «{0}»?', name). Нет перевода → русский текст.
 */
export function tr(text: string, ...args: unknown[]): string {
  const template = lang === 'tg' ? (tg[text] ?? text) : text;
  return args.length ? template.replace(/\{(\d+)\}/g, (m, i: string) => (Number(i) < args.length ? String(args[Number(i)]) : m)) : template;
}
