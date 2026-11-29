import { useEffect, useMemo, useRef, useState } from 'react';
import { divIcon, latLngBounds, type DivIcon, type LatLngBounds } from 'leaflet';
import { CircleMarker, MapContainer, Marker, Popup, TileLayer, ZoomControl, useMap, useMapEvents } from 'react-leaflet';
import type { GetStadiumDTOs } from '@/shared/api';
import { tr } from '@/shared/i18n/tr';
import { clusterize, kindOf, MAX_BOUNDS, TAJIKISTAN_BOUNDS, type MapNode, type VenueKind } from './geo';

/** Команды карте от страницы (новый nonce = выполнить снова) */
export type MapCommand =
  | { type: 'fit'; bounds: [[number, number], [number, number]]; nonce: number }
  | { type: 'fly'; lat: number; lng: number; zoom: number; nonce: number };

// Иконки (lucide: trophy / gamepad-2), цвет — currentColor, задаётся токенами в .map-pin
const SPORT_SVG =
  '<svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M6 9H4.5a2.5 2.5 0 0 1 0-5H6"/><path d="M18 9h1.5a2.5 2.5 0 0 0 0-5H18"/><path d="M4 22h16"/><path d="M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22"/><path d="M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22"/><path d="M18 2H6v7a6 6 0 0 0 12 0V2Z"/></svg>';
const ESPORTS_SVG =
  '<svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><line x1="6" x2="10" y1="11" y2="11"/><line x1="8" x2="8" y1="9" y2="13"/><line x1="15" x2="15.01" y1="12" y2="12"/><line x1="18" x2="18.01" y1="10" y2="10"/><path d="M17.32 5H6.68a4 4 0 0 0-3.978 3.59c-.006.052-.01.101-.017.152C2.604 9.416 2 14.456 2 16a3 3 0 0 0 3 3c1 0 1.5-.5 2-1l1.414-1.414A2 2 0 0 1 9.828 16h4.344a2 2 0 0 1 1.414.586L17 18c.5.5 1 1 2 1a3 3 0 0 0 3-3c0-1.545-.604-6.584-.685-7.258-.007-.05-.011-.1-.017-.151A4 4 0 0 0 17.32 5z"/></svg>';

const iconCache = new Map<string, DivIcon>();

function pinIcon(kind: VenueKind, selected: boolean): DivIcon {
  const key = `${kind}:${selected}`;
  let icon = iconCache.get(key);
  if (!icon) {
    const size = selected ? 46 : 36;
    icon = divIcon({
      className: 'map-pin-wrap',
      html: `<span class="map-pin" data-kind="${kind}" data-selected="${selected}">${kind === 'sport' ? SPORT_SVG : ESPORTS_SVG}</span>`,
      iconSize: [size, size],
      iconAnchor: [size / 2, size / 2],
    });
    iconCache.set(key, icon);
  }
  return icon;
}

function clusterIcon(count: number, kinds: Set<VenueKind>, selected: boolean): DivIcon {
  const mix = kinds.size > 1 ? 'mixed' : [...kinds][0];
  const key = `c:${count}:${mix}:${selected}`;
  let icon = iconCache.get(key);
  if (!icon) {
    const size = count < 10 ? 40 : count < 100 ? 46 : 52;
    icon = divIcon({
      className: 'map-pin-wrap',
      html: `<span class="map-cluster" data-kind="${mix}" data-selected="${selected}">${count}</span>`,
      iconSize: [size, size],
      iconAnchor: [size / 2, size / 2],
    });
    iconCache.set(key, icon);
  }
  return icon;
}

interface CanvasProps {
  venues: GetStadiumDTOs[];
  selectedId: string | null;
  onSelect: (id: string) => void;
  onViewportChange: (bounds: LatLngBounds) => void;
  command: MapCommand | null;
  userPosition: { lat: number; lng: number } | null;
}

function Layer({ venues, selectedId, onSelect, onViewportChange, command, userPosition }: CanvasProps) {
  const map = useMap();
  const [zoom, setZoom] = useState(() => map.getZoom());
  const [chooser, setChooser] = useState<Extract<MapNode<GetStadiumDTOs>, { type: 'cluster' }> | null>(null);
  const reportRef = useRef(onViewportChange);
  reportRef.current = onViewportChange;

  useMapEvents({
    zoomend: () => {
      setZoom(map.getZoom());
      setChooser(null);
    },
    moveend: () => reportRef.current(map.getBounds()),
  });

  // первый отчёт о видимой области — сразу после монтирования
  useEffect(() => {
    reportRef.current(map.getBounds());
  }, [map]);

  // команды: «показать всё», переход к городу, «рядом со мной»
  useEffect(() => {
    if (!command) return;
    if (command.type === 'fit') map.flyToBounds(command.bounds, { padding: [48, 48], maxZoom: 15, duration: 0.8 });
    else map.flyTo([command.lat, command.lng], command.zoom, { duration: 0.8 });
  }, [command, map]);

  // выбранный объект: подвести карту, если он вне вида или слишком мелко
  const selected = venues.find((v) => v.id === selectedId);
  useEffect(() => {
    if (!selected) return;
    const target: [number, number] = [selected.latitude, selected.longitude];
    const inView = map.getBounds().pad(-0.15).contains(target);
    if (!inView || map.getZoom() < 13) map.flyTo(target, Math.max(map.getZoom(), 15), { duration: 0.6 });
    // только при смене выбранного объекта
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selected?.id]);

  const nodes = useMemo(() => clusterize(venues, map, zoom), [venues, map, zoom]);

  return (
    <>
      {nodes.map((node) =>
        node.type === 'single' ? (
          <Marker
            key={node.key}
            position={[node.lat, node.lng]}
            icon={pinIcon(kindOf(node.item), node.item.id === selectedId)}
            title={node.item.name}
            alt={node.item.name}
            zIndexOffset={node.item.id === selectedId ? 1000 : 0}
            eventHandlers={{ click: () => onSelect(node.item.id) }}
          />
        ) : (
          <Marker
            key={node.key}
            position={[node.lat, node.lng]}
            icon={clusterIcon(node.items.length, new Set(node.items.map(kindOf)), node.items.some((i) => i.id === selectedId))}
            zIndexOffset={node.items.some((i) => i.id === selectedId) ? 1000 : 0}
            title={tr('{0} объектов — нажмите, чтобы приблизить', node.items.length)}
            alt={tr('{0} объектов — нажмите, чтобы приблизить', node.items.length)}
            eventHandlers={{
              click: () => {
                if (node.spread && map.getZoom() < map.getMaxZoom()) {
                  map.flyToBounds(latLngBounds(node.items.map((i) => [i.latitude, i.longitude] as [number, number])), {
                    padding: [64, 64],
                    maxZoom: 18,
                    duration: 0.6,
                  });
                } else {
                  setChooser(node); // точки в одном месте — выбор из списка
                }
              },
            }}
          />
        ),
      )}

      {chooser && (
        <Popup
          position={[chooser.lat, chooser.lng]}
          eventHandlers={{ remove: () => setChooser(null) }}
          className="map-chooser"
          autoPanPaddingTopLeft={[16, 96]}
          autoPanPaddingBottomRight={[16, 72]}
        >
          <p className="label mb-2 text-muted">{tr('{0} объектов по этому адресу', chooser.items.length)}</p>
          <ul className="max-h-60 space-y-1 overflow-y-auto">
            {chooser.items.map((v) => (
              <li key={v.id}>
                <button
                  type="button"
                  onClick={() => {
                    setChooser(null);
                    onSelect(v.id);
                  }}
                  className="flex min-h-11 w-full items-center gap-2 rounded-lg px-2 text-left text-sm hover:bg-surface-2"
                >
                  <span className="map-dot" data-kind={kindOf(v)} aria-hidden />
                  <span className="min-w-0 flex-1 truncate font-semibold text-ink">{v.name}</span>
                  <span className="mono text-xs text-muted">★ {v.averageRating > 0 ? v.averageRating.toFixed(1) : '—'}</span>
                </button>
              </li>
            ))}
          </ul>
        </Popup>
      )}

      {userPosition && (
        <CircleMarker
          center={[userPosition.lat, userPosition.lng]}
          radius={8}
          pathOptions={{ color: 'var(--surface)', weight: 3, fillColor: 'var(--status-info)', fillOpacity: 1 }}
        >
          <Popup>{tr('Вы здесь')}</Popup>
        </CircleMarker>
      )}
    </>
  );
}

export function VenueMapCanvas(props: CanvasProps) {
  return (
    <MapContainer
      bounds={TAJIKISTAN_BOUNDS}
      maxBounds={MAX_BOUNDS}
      maxBoundsViscosity={0.9}
      minZoom={5}
      maxZoom={18}
      zoomControl={false}
      scrollWheelZoom
      className="h-full w-full"
      aria-label={tr('Карта площадок и клубов Таджикистана')}
    >
      <TileLayer
        attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        maxZoom={19}
      />
      <ZoomControl position="bottomright" zoomInTitle={tr('Приблизить')} zoomOutTitle={tr('Отдалить')} />
      <Layer {...props} />
    </MapContainer>
  );
}
