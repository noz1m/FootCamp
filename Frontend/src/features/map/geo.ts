import type { LatLngBoundsExpression, Map as LeafletMap } from 'leaflet';
import type { GetStadiumDTOs } from '@/shared/api';
import { tr } from '@/shared/i18n/tr';

/** Таджикистан целиком (ЮЗ — СВ). Стартовый вид карты. */
export const TAJIKISTAN_BOUNDS: [[number, number], [number, number]] = [
  [36.67, 67.34],
  [41.05, 75.15],
];

/** Куда можно утащить карту: Таджикистан с запасом (соседние приграничные города тоже видны). */
export const MAX_BOUNDS: LatLngBoundsExpression = [
  [34.5, 60.0],
  [44.5, 80.5],
];

/** Быстрый переход к городам (язык фиксируется при загрузке страницы, поэтому tr на уровне модуля корректен). */
export const CITIES: { name: string; lat: number; lng: number; zoom: number }[] = [
  { name: tr('Душанбе'), lat: 38.5598, lng: 68.787, zoom: 12 },
  { name: tr('Худжанд'), lat: 40.2826, lng: 69.6219, zoom: 13 },
  { name: tr('Бохтар'), lat: 37.8364, lng: 68.7806, zoom: 13 },
  { name: tr('Куляб'), lat: 37.9146, lng: 69.7845, zoom: 13 },
  { name: tr('Истаравшан'), lat: 39.9108, lng: 69.0064, zoom: 13 },
  { name: tr('Хорог'), lat: 37.4897, lng: 71.553, zoom: 13 },
];

export type VenueKind = 'sport' | 'esports';
export const kindOf = (v: Pick<GetStadiumDTOs, 'venueType'>): VenueKind => (v.venueType === 'computer_club' ? 'esports' : 'sport');

/** Есть ли у объекта настоящие координаты (0,0 — «не указаны») */
export const hasCoords = (v: Pick<GetStadiumDTOs, 'latitude' | 'longitude'>) =>
  Number.isFinite(v.latitude) && Number.isFinite(v.longitude) && (v.latitude !== 0 || v.longitude !== 0);

/** Расстояние по прямой, км (формула гаверсинуса) */
export function distanceKm(a: { lat: number; lng: number }, b: { lat: number; lng: number }): number {
  const R = 6371;
  const rad = (d: number) => (d * Math.PI) / 180;
  const dLat = rad(b.lat - a.lat);
  const dLng = rad(b.lng - a.lng);
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(rad(a.lat)) * Math.cos(rad(b.lat)) * Math.sin(dLng / 2) ** 2;
  return 2 * R * Math.asin(Math.sqrt(h));
}

export type MapNode<T> =
  | { type: 'single'; key: string; item: T; lat: number; lng: number }
  | { type: 'cluster'; key: string; items: T[]; lat: number; lng: number; spread: boolean };

const CELL_PX = 64;
/** Начиная с этого зума кластеры не собираем (кроме точек в одном здании) */
export const CLUSTER_UNTIL_ZOOM = 16;

/**
 * Группировка по сетке в пикселях текущего зума: близкие пины сливаются в кружок с числом.
 * Точки с одинаковыми координатами остаются кластером на любом зуме (spread=false) —
 * их не развести приближением, поэтому по клику показывается список.
 */
export function clusterize<T extends { id: string; latitude: number; longitude: number }>(
  items: T[],
  map: LeafletMap,
  zoom: number,
): MapNode<T>[] {
  const groups = new Map<string, T[]>();
  for (const item of items) {
    let key: string;
    if (zoom >= CLUSTER_UNTIL_ZOOM) {
      key = `${item.latitude.toFixed(5)}:${item.longitude.toFixed(5)}`;
    } else {
      const p = map.project([item.latitude, item.longitude], zoom);
      key = `${Math.floor(p.x / CELL_PX)}:${Math.floor(p.y / CELL_PX)}`;
    }
    const bucket = groups.get(key);
    if (bucket) bucket.push(item);
    else groups.set(key, [item]);
  }

  return [...groups.entries()].flatMap(([key, group]): MapNode<T>[] => {
    const lat = group.reduce((s, i) => s + i.latitude, 0) / group.length;
    const lng = group.reduce((s, i) => s + i.longitude, 0) / group.length;
    const first = group[0];
    if (!first) return [];
    if (group.length === 1) return [{ type: 'single', key: first.id, item: first, lat, lng }];
    const sameSpot = group.every((i) => Math.abs(i.latitude - first.latitude) < 1e-5 && Math.abs(i.longitude - first.longitude) < 1e-5);
    return [{ type: 'cluster', key: `c:${key}:${group.length}`, items: group, lat, lng, spread: !sameSpot }];
  });
}
