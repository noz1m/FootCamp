import { useCallback, useEffect, useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import type { LatLngBounds } from 'leaflet';
import { Gamepad2, List, LocateFixed, Map as MapIcon, Search, Trophy, X } from 'lucide-react';
import { stadiumsApi, type GetStadiumDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { tr } from '@/shared/i18n/tr';
import { cn } from '@/shared/lib/cn';
import { formatMoney, formatNumber } from '@/shared/lib/format';
import { sportTypeNames } from '@/shared/lib/labels';
import { universeOf } from '@/shared/theme/theme';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';
import { Spinner, useToast } from '@/shared/ui';
import { CITIES, distanceKm, hasCoords, kindOf, TAJIKISTAN_BOUNDS } from './geo';
import { VenueMapCanvas, type MapCommand } from './VenueMapCanvas';
import { VenuePanel, type PanelTab } from './VenuePanel';

type KindFilter = 'all' | 'sport' | 'esports';

const DEFAULTS = { type: '', sport: '', q: '', rating: '', venue: '', tab: '', book: '' };
const PAGE = 100;
const MAX_PAGES = 10; // до 1000 объектов на карте

/** Все объекты для карты (площадки + клубы) — одним списком, постранично с сервера */
async function loadAllVenues(): Promise<GetStadiumDTOs[]> {
  const first = await stadiumsApi.list({ pageNumber: 1, pageSize: PAGE, sortBy: 'rating', sortDescending: true });
  const rest = await Promise.all(
    Array.from({ length: Math.min(first.totalPages, MAX_PAGES) - 1 }, (_, i) =>
      stadiumsApi.list({ pageNumber: i + 2, pageSize: PAGE, sortBy: 'rating', sortDescending: true }),
    ),
  );
  return [first, ...rest].flatMap((p) => p.items);
}

export function MapPage() {
  const theme = useRouteTheme();
  const toast = useToast();
  const [url, setUrl] = useUrlState(DEFAULTS);
  const kind: KindFilter = url.type === 'all' || url.type === 'sport' || url.type === 'esports' ? url.type : universeOf(theme);
  const [bounds, setBounds] = useState<LatLngBounds | null>(null);
  const [command, setCommand] = useState<MapCommand | null>(null);
  const [userPos, setUserPos] = useState<{ lat: number; lng: number } | null>(null);
  const [listOpen, setListOpen] = useState(false); // мобильный список
  useDocumentTitle(tr('Карта площадок и клубов'));

  const { data: venues = [], isLoading, error } = useQuery({
    queryKey: [...queryKeys.stadiums({ map: true }), 'all'],
    queryFn: loadAllVenues,
    staleTime: 60_000,
  });

  const sportOptions = useMemo(() => {
    const names = new Set(venues.flatMap((v) => (kindOf(v) === 'sport' && v.sportTypeName ? [v.sportTypeName.toLowerCase()] : [])));
    return [...names].sort();
  }, [venues]);

  const filtered = useMemo(() => {
    const q = url.q.trim().toLowerCase();
    return venues.filter((v) => {
      if (!hasCoords(v)) return false;
      if (kind !== 'all' && kindOf(v) !== kind) return false;
      if (url.sport && kind !== 'esports' && (kindOf(v) !== 'sport' || v.sportTypeName?.toLowerCase() !== url.sport)) return false;
      if (url.rating && v.averageRating < Number(url.rating)) return false;
      if (q && !`${v.name} ${v.address} ${v.city}`.toLowerCase().includes(q)) return false;
      return true;
    });
  }, [venues, kind, url.sport, url.rating, url.q]);

  const distanceTo = useCallback((v: GetStadiumDTOs) => (userPos ? distanceKm(userPos, { lat: v.latitude, lng: v.longitude }) : null), [userPos]);

  // список = то, что видно на карте; рядом со мной — по расстоянию, иначе по рейтингу
  const inView = useMemo(() => {
    const visible = bounds ? filtered.filter((v) => bounds.contains([v.latitude, v.longitude])) : filtered;
    return [...visible].sort((a, b) => (userPos ? (distanceTo(a) ?? 0) - (distanceTo(b) ?? 0) : b.averageRating - a.averageRating));
  }, [filtered, bounds, userPos, distanceTo]);
  const outside = filtered.length - inView.length;

  const selected = venues.find((v) => v.id === url.venue) ?? null;
  const tab: PanelTab = url.tab === 'book' || url.book === '1' ? 'book' : url.tab === 'reviews' ? 'reviews' : 'info';

  const select = (id: string, nextTab: PanelTab = 'info') => {
    setUrl({ venue: id, tab: nextTab === 'info' ? '' : nextTab, book: '' }, { resetPage: false });
    setListOpen(false);
  };
  const close = useCallback(() => setUrl({ venue: '', tab: '', book: '' }, { resetPage: false }), [setUrl]);

  useEffect(() => {
    if (!selected) return;
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && close();
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [selected, close]);

  const fitAll = () => {
    if (filtered.length === 0) return;
    const lats = filtered.map((v) => v.latitude);
    const lngs = filtered.map((v) => v.longitude);
    setCommand({ type: 'fit', bounds: [[Math.min(...lats), Math.min(...lngs)], [Math.max(...lats), Math.max(...lngs)]], nonce: Date.now() });
  };

  const locate = () => {
    if (!navigator.geolocation) {
      toast.error(tr('Геолокация не поддерживается браузером'));
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        const p = { lat: pos.coords.latitude, lng: pos.coords.longitude };
        setUserPos(p);
        setCommand({ type: 'fly', lat: p.lat, lng: p.lng, zoom: 13, nonce: Date.now() });
      },
      () => toast.error(tr('Не удалось определить местоположение')),
      { enableHighAccuracy: true, timeout: 10_000 },
    );
  };

  const filters = (
    <div className="space-y-3">
      <div className="relative">
        <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted" aria-hidden />
        <input
          type="search"
          className="control pl-9"
          placeholder={tr('Название, адрес или город…')}
          aria-label={tr('Поиск по карте')}
          value={url.q}
          onChange={(e) => setUrl({ q: e.target.value }, { resetPage: false })}
        />
      </div>
      <div role="radiogroup" aria-label={tr('Тип объектов')} className="universe-switch w-full">
        {(
          [
            ['all', tr('Все')],
            ['sport', tr('Спорт')],
            ['esports', tr('Киберспорт')],
          ] as const
        ).map(([value, label]) => (
          <button
            key={value}
            type="button"
            role="radio"
            aria-checked={kind === value}
            aria-selected={kind === value}
            onClick={() => setUrl({ type: value, sport: value === 'esports' ? '' : url.sport }, { resetPage: false })}
            className="flex-1 justify-center"
          >
            {value === 'sport' && <Trophy className="mr-1.5 size-3.5" aria-hidden />}
            {value === 'esports' && <Gamepad2 className="mr-1.5 size-3.5" aria-hidden />}
            {label}
          </button>
        ))}
      </div>
      <div className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1">
        {kind !== 'esports' &&
          sportOptions.map((s) => (
            <button key={s} type="button" className="chip shrink-0" aria-pressed={url.sport === s} onClick={() => setUrl({ sport: url.sport === s ? '' : s }, { resetPage: false })}>
              {sportTypeNames[s] ?? s}
            </button>
          ))}
        <button type="button" className="chip shrink-0" aria-pressed={url.rating === '4'} onClick={() => setUrl({ rating: url.rating === '4' ? '' : '4' }, { resetPage: false })}>
          ★ 4+
        </button>
      </div>
    </div>
  );

  const list = (
    <ul className="divide-y divide-rule-soft" aria-label={tr('Объекты на карте')}>
      {inView.map((v) => {
        const d = distanceTo(v);
        return (
          <li key={v.id}>
            <button
              type="button"
              onClick={() => select(v.id)}
              aria-current={v.id === url.venue ? 'true' : undefined}
              className={cn('flex min-h-16 w-full items-start gap-3 px-4 py-3 text-left hover:bg-surface-2', v.id === url.venue && 'bg-surface-2')}
            >
              <span className="map-dot mt-1.5" data-kind={kindOf(v)} aria-hidden />
              <span className="min-w-0 flex-1">
                <span className="block truncate font-bold text-ink">{v.name}</span>
                <span className="block truncate text-[13px] text-muted">
                  {v.address}
                  {d !== null && ` · ${tr('{0} км', formatNumber(d, 1))}`}
                </span>
              </span>
              <span className="shrink-0 text-right">
                <span className="mono block text-sm text-ink">{formatMoney(v.pricePerHour)}</span>
                <span className="mono block text-xs text-muted">★ {v.averageRating > 0 ? formatNumber(v.averageRating, 1) : '—'}</span>
              </span>
            </button>
          </li>
        );
      })}
    </ul>
  );

  const listHeader = (
    <p className="label px-4 py-3 text-muted" aria-live="polite">
      {isLoading ? tr('Загрузка…') : tr('В этой области: {0} из {1}', inView.length, filtered.length)}
    </p>
  );

  return (
    <div className="map-page relative flex overflow-hidden">
      {/* ---------- Десктоп: фильтры + список ---------- */}
      <aside className="hidden w-[380px] shrink-0 flex-col border-r border-rule-soft bg-bg lg:flex">
        <div className="border-b border-rule-soft p-4">
          <h1 className="display mb-3 text-[32px] leading-none text-ink">{tr('Карта')}</h1>
          {filters}
        </div>
        {listHeader}
        <div className="flex-1 overflow-y-auto">
          {inView.length === 0 && !isLoading ? <EmptyHint outside={outside} onFit={fitAll} /> : list}
        </div>
      </aside>

      {/* ---------- Карта ---------- */}
      <div className="relative min-w-0 flex-1">
        <VenueMapCanvas
          venues={filtered}
          selectedId={selected?.id ?? null}
          onSelect={(id) => select(id)}
          onViewportChange={setBounds}
          command={command}
          userPosition={userPos}
        />

        {/* мобильные фильтры поверх карты */}
        <div className="pointer-events-none absolute inset-x-0 top-0 z-10 p-3 lg:hidden">
          <div className="card pointer-events-auto border border-rule p-3">{filters}</div>
        </div>

        {/* города */}
        <div className={cn('pointer-events-none absolute inset-x-0 top-0 z-10 hidden px-4 pt-4 lg:block', selected && 'lg:pr-[432px]')}>
          <div className="pointer-events-auto flex flex-wrap gap-2" role="group" aria-label={tr('Быстрый переход')}>
            <button type="button" className="chip bg-surface" onClick={() => setCommand({ type: 'fit', bounds: TAJIKISTAN_BOUNDS, nonce: Date.now() })}>
              {tr('Весь Таджикистан')}
            </button>
            {CITIES.map((c) => (
              <button key={c.name} type="button" className="chip bg-surface" onClick={() => setCommand({ type: 'fly', lat: c.lat, lng: c.lng, zoom: c.zoom, nonce: Date.now() })}>
                {c.name}
              </button>
            ))}
          </div>
        </div>

        {/* подсказка: часть объектов за пределами вида */}
        {!isLoading && outside > 0 && (
          <div className={cn('absolute inset-x-0 bottom-20 z-10 flex justify-center px-3 lg:bottom-6', selected && 'lg:pr-[432px]')}>
            <button type="button" onClick={fitAll} className="btn btn-primary btn-sm">
              <MapIcon className="size-4" aria-hidden />
              {tr('Ещё {0} вне карты — показать все', outside)}
            </button>
          </div>
        )}

        <button
          type="button"
          onClick={locate}
          className="btn btn-secondary btn-sm absolute bottom-[124px] right-[10px] z-10 !bg-surface"
          aria-label={tr('Рядом со мной')}
          title={tr('Рядом со мной')}
        >
          <LocateFixed className="size-4" aria-hidden />
          <span className="hidden sm:inline">{tr('Рядом со мной')}</span>
        </button>

        {isLoading && (
          <div className="absolute inset-0 z-10 flex items-center justify-center bg-bg/40">
            <Spinner size="lg" className="text-primary" />
          </div>
        )}
        {error && (
          <div role="alert" className="absolute inset-x-3 top-40 z-10 rounded-lg bg-danger-bg p-3 text-sm text-danger lg:top-20">
            {tr('Не удалось загрузить объекты. Обновите страницу.')}
          </div>
        )}

        {/* мобильная кнопка списка */}
        <button type="button" onClick={() => setListOpen(true)} className="btn btn-primary absolute bottom-4 left-1/2 z-10 -translate-x-1/2 lg:hidden">
          <List className="size-4" aria-hidden />
          {tr('Список ({0})', inView.length)}
        </button>
      </div>

      {/* ---------- Карточка объекта: справа (десктоп) / снизу (мобильный) ---------- */}
      {selected && (
        <div className="venue-panel card border border-rule" role="dialog" aria-modal="false" aria-labelledby="venue-panel-title">
          <VenuePanel
            key={selected.id}
            venue={selected}
            tab={tab}
            onTab={(t) => setUrl({ tab: t === 'info' ? '' : t, book: '' }, { resetPage: false })}
            onClose={close}
            distanceKm={distanceTo(selected)}
          />
        </div>
      )}

      {/* ---------- Мобильный список ---------- */}
      {listOpen && (
        <div className="fixed inset-0 z-[var(--z-overlay)] flex flex-col bg-bg lg:hidden" role="dialog" aria-modal="true" aria-label={tr('Объекты на карте')}>
          <div className="flex items-center justify-between border-b border-rule-soft px-4 py-2">
            {listHeader}
            <button type="button" onClick={() => setListOpen(false)} className="flex size-11 items-center justify-center" aria-label={tr('Закрыть список')}>
              <X className="size-5" aria-hidden />
            </button>
          </div>
          <div className="flex-1 overflow-y-auto">{inView.length === 0 ? <EmptyHint outside={outside} onFit={() => { setListOpen(false); fitAll(); }} /> : list}</div>
        </div>
      )}
    </div>
  );
}

function EmptyHint({ outside, onFit }: { outside: number; onFit: () => void }) {
  return (
    <div className="space-y-3 p-6 text-center text-sm text-muted">
      <p>{tr('В этой области объектов нет.')}</p>
      {outside > 0 && (
        <button type="button" onClick={onFit} className="btn btn-secondary btn-sm">
          {tr('Показать все ({0})', outside)}
        </button>
      )}
    </div>
  );
}
