#!/usr/bin/env node
// Генерирует TypeScript-типы из C# DTO/фильтров бэкенда (Backend/Domain/DTOs, Filter, Pagination).
// Контроллеры возвращают IActionResult, поэтому в OpenAPI нет типов ответов — источник правды здесь сами DTO.
//
//   npm run api:types         — перегенерировать src/shared/api/generated.ts
//   npm run api:types:check   — проверить, что файл актуален (для CI)
import { readdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join, dirname, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repoRoot = join(here, '..', '..');
const sourceDirs = ['Backend/Domain/DTOs', 'Backend/Domain/Filter', 'Backend/Domain/Pagination'].map((d) => join(repoRoot, d));
const outFile = join(here, '..', 'src', 'shared', 'api', 'generated.ts');

const STRING_TYPES = new Set(['string', 'Guid', 'DateTime', 'DateTimeOffset', 'DateOnly', 'TimeOnly', 'TimeSpan', 'char']);
const NUMBER_TYPES = new Set(['int', 'long', 'short', 'byte', 'decimal', 'double', 'float', 'uint', 'ulong']);
const LIST_TYPES = /^(?:List|IList|IReadOnlyList|IEnumerable|ICollection|IReadOnlyCollection|HashSet)<(.+)>$/;

function walk(dir) {
  if (!existsSync(dir)) return [];
  return readdirSync(dir, { withFileTypes: true }).flatMap((e) =>
    e.isDirectory() ? walk(join(dir, e.name)) : e.name.endsWith('.cs') ? [join(dir, e.name)] : [],
  );
}

function splitGenericArgs(s) {
  const parts = [];
  let depth = 0;
  let current = '';
  for (const ch of s) {
    if (ch === '<') depth++;
    if (ch === '>') depth--;
    if (ch === ',' && depth === 0) {
      parts.push(current.trim());
      current = '';
    } else current += ch;
  }
  if (current.trim()) parts.push(current.trim());
  return parts;
}

function mapType(cs, known, unresolved) {
  let t = cs.trim();
  let nullable = false;
  if (t.endsWith('?')) {
    nullable = true;
    t = t.slice(0, -1);
  }

  let ts;
  const list = t.match(LIST_TYPES);
  if (t.endsWith('[]')) ts = `${mapType(t.slice(0, -2), known, unresolved).ts}[]`;
  else if (list) ts = `${wrap(mapType(list[1], known, unresolved).ts)}[]`;
  else if (/^(?:Dictionary|IDictionary|IReadOnlyDictionary)<(.+)>$/.test(t)) {
    const [, value] = splitGenericArgs(t.slice(t.indexOf('<') + 1, -1));
    ts = `Record<string, ${mapType(value, known, unresolved).ts}>`;
  } else if (STRING_TYPES.has(t)) ts = 'string';
  else if (NUMBER_TYPES.has(t)) ts = 'number';
  else if (t === 'bool') ts = 'boolean';
  else if (t === 'object') ts = 'unknown';
  else {
    if (!known.has(t)) unresolved.add(t);
    ts = t;
  }
  return { ts, nullable };
}

const wrap = (ts) => (ts.includes('|') ? `(${ts})` : ts);

function parseFile(file) {
  const text = readFileSync(file, 'utf8');
  const classes = [];
  const classRe = /public\s+(?:sealed\s+|partial\s+)*class\s+(\w+)(?:\s*:\s*(\w+))?\s*\{/g;
  let m;
  while ((m = classRe.exec(text))) {
    // тело класса — до парной закрывающей скобки
    let depth = 1;
    let i = classRe.lastIndex;
    while (i < text.length && depth > 0) {
      if (text[i] === '{') depth++;
      else if (text[i] === '}') depth--;
      i++;
    }
    const body = text.slice(classRe.lastIndex, i - 1);
    classes.push({ name: m[1], base: m[2] ?? null, body, file });
  }
  return classes;
}

function parseProperties(body) {
  const props = [];
  const propRe = /public\s+(?!static|const|class|override\s+string\s+ToString)([\w<>?,\s[\]]+?)\s+(\w+)\s*\{\s*get(?:[^}]*\})?[^\n]*/g;
  let m;
  while ((m = propRe.exec(body))) {
    const line = m[0];
    const hasInitializer = /\}\s*=\s*(?!null!)[^;]+;/.test(line);
    const comment = line.match(/\/\/\s*(.+)$/)?.[1]?.trim();
    props.push({ type: m[1].replace(/\s+/g, ' ').trim(), name: m[2], hasInitializer, comment });
  }
  return props;
}

// Точная копия JsonNamingPolicy.CamelCase из System.Text.Json: "VIPZoneAvailable" → "vipZoneAvailable", "TotalPCs" → "totalPCs"
function camel(name) {
  const chars = [...name];
  for (let i = 0; i < chars.length; i++) {
    if (i === 1 && !isUpper(chars[i])) break;
    const hasNext = i + 1 < chars.length;
    if (i > 0 && hasNext && !isUpper(chars[i + 1])) {
      if (chars[i + 1] === ' ') chars[i] = chars[i].toLowerCase();
      break;
    }
    chars[i] = chars[i].toLowerCase();
  }
  return chars.join('');
}
const isUpper = (c) => c !== c.toLowerCase() && c === c.toUpperCase();

// request — то, что клиент отправляет; filter — query-параметры списков; response — то, что приходит от API
const REQUEST_NAME = /^(?:Create|Update|Set|Record|Confirm|Invite|Reject|Resolve|Cancel|Login|Register|Reset|PasswordChange|RefreshToken|OwnerResponse)/;
function classify(cls) {
  if (cls.name === 'ValidFilter' || cls.name.endsWith('Filter') || cls.file.includes('/Filter/')) return 'filter';
  return REQUEST_NAME.test(cls.name) ? 'request' : 'response';
}

function generate() {
  const files = sourceDirs.flatMap(walk).sort();
  const classes = files.flatMap(parseFile);
  const known = new Set(classes.map((c) => c.name));
  const unresolved = new Set();

  const seen = new Set();
  const blocks = [];
  for (const cls of classes.sort((a, b) => a.name.localeCompare(b.name))) {
    if (seen.has(cls.name)) throw new Error(`Duplicate DTO name: ${cls.name}`);
    seen.add(cls.name);

    const props = parseProperties(cls.body);
    const kind = classify(cls);
    const lines = props.map((p) => {
      const { ts, nullable } = mapType(p.type, known, unresolved);
      // фильтры — query-параметры, всё необязательно; запросы — необязательно то, у чего есть значение по умолчанию;
      // ответы — сервер всегда отдаёт поле, необязательность только у nullable
      const optional = kind === 'filter' || nullable || (kind === 'request' && p.hasInitializer);
      const doc = p.comment ? `  /** ${p.comment.replace(/\*\//g, '* /')} */\n` : '';
      return `${doc}  ${camel(p.name)}${optional ? '?' : ''}: ${ts}${nullable ? ' | null' : ''};`;
    });
    const ext = cls.base && known.has(cls.base) ? ` extends ${cls.base}` : '';
    const source = relative(repoRoot, cls.file).replaceAll('\\', '/');
    blocks.push(`/** ${source} */\nexport interface ${cls.name}${ext} {\n${lines.join('\n')}\n}`);
  }

  if (unresolved.size) throw new Error(`Unresolved C# types: ${[...unresolved].join(', ')}`);

  return [
    '// AUTO-GENERATED by scripts/generate-api-types.mjs from the C# DTOs. Do not edit by hand.',
    '// Run `npm run api:types` after changing Backend/Domain/DTOs or Backend/Domain/Filter.',
    '/* eslint-disable */',
    '',
    blocks.join('\n\n'),
    '',
  ].join('\n');
}

const output = generate();
if (process.argv.includes('--check')) {
  const current = existsSync(outFile) ? readFileSync(outFile, 'utf8') : '';
  if (current !== output) {
    console.error('src/shared/api/generated.ts is out of date. Run `npm run api:types`.');
    process.exit(1);
  }
  console.log('API types are up to date.');
} else {
  writeFileSync(outFile, output);
  console.log(`Generated ${relative(process.cwd(), outFile)}`);
}
