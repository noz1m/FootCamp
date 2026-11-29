import { describe, expect, it } from 'vitest';
import { dictionaries } from '@/shared/i18n/dict';
import { tg } from '@/shared/i18n/tg';

// Исходники как текст через Vite (без node:fs — тесты компилируются вместе с приложением, без типов Node)
const sources = import.meta.glob(['../**/*.{ts,tsx}', '!../test/**', '!../**/*.test.*'], {
  query: '?raw',
  import: 'default',
  eager: true,
}) as Record<string, string>;

const placeholders = (s: string) => (s.match(/\{\d+\}/g) ?? []).sort().join();

describe('i18n RU/TJ', () => {
  const keys = new Set<string>();
  for (const text of Object.values(sources)) {
    for (const m of text.matchAll(/\btr\('((?:[^'\\]|\\.)*)'/g)) {
      keys.add((m[1] ?? '').replace(/\\n/g, '\n').replace(/\\(['\\])/g, '$1'));
    }
  }

  it('every tr() string has a Tajik translation', () => {
    expect(keys.size).toBeGreaterThan(500);
    expect([...keys].filter((k) => !(k in tg))).toEqual([]);
  });

  it('translations keep the {n} placeholders', () => {
    expect(Object.entries(tg).filter(([ru, tj]) => placeholders(ru) !== placeholders(tj))).toEqual([]);
  });

  it('no Russian left in the Tajik dictionaries', () => {
    // буквы, которых нет в таджикском алфавите: ы, щ, ь (в заимствованиях встречаются редко — проверяем явные промахи)
    const suspicious = [...Object.values(tg), ...Object.values(dictionaries.tg)].filter((s) => /[ыщ]/i.test(s));
    expect(suspicious).toEqual([]);
  });
});
