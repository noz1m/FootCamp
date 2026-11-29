import { useEffect, useMemo } from 'react';
import { Link } from 'react-router';
import { divIcon } from 'leaflet';
import { MapContainer, Marker, Popup, TileLayer, useMap, useMapEvents } from 'react-leaflet';
import { formatMoney } from '@/shared/lib/format';
import { Stars } from '@/shared/ui';
import { tr } from '@/shared/i18n/tr';

export interface MapVenueItem {
  id: string;
  name: string;
  address: string;
  latitude: number;
  longitude: number;
  pricePerHour: number;
  averageRating: number;
  venueType?: string;
}

// Центр по умолчанию — Ташкент (совпадает с App:TimeZone = Asia/Tashkent на бэкенде)
const DEFAULT_CENTER: [number, number] = [41.2995, 69.2401];

function createVenueIcon(isClub: boolean) {
  // цвета маркеров — токены темы (sport: --primary, клубы: --ink), без теней (DS 3.6)
  const bg = isClub ? 'var(--ink)' : 'var(--primary)';
  const fg = isClub ? 'var(--bg)' : 'var(--on-primary)';
  const svg = isClub
    ? '<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="6" x2="10" y1="11" y2="11"/><line x1="8" x2="8" y1="9" y2="13"/><line x1="15" x2="15.01" y1="12" y2="12"/><line x1="18" x2="18.01" y1="10" y2="10"/><path d="M17.32 5H6.68a4 4 0 0 0-3.978 3.59c-.006.052-.01.101-.017.152C2.604 9.416 2 14.456 2 16a3 3 0 0 0 3 3c1 0 1.5-.5 2-1l1.414-1.414A2 2 0 0 1 9.828 16h4.344a2 2 0 0 1 1.414.586L17 18c.5.5 1 1 2 1a3 3 0 0 0 3-3c0-1.545-.604-6.584-.685-7.258-.007-.05-.011-.1-.017-.151A4 4 0 0 0 17.32 5z"/></svg>'
    : '<svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M20 10c0 4.993-5.539 10.193-7.399 11.799a1 1 0 0 1-1.202 0C9.539 20.193 4 14.993 4 10a8 8 0 0 1 16 0"/><circle cx="12" cy="10" r="3"/></svg>';

  return divIcon({
    className: 'custom-venue-marker',
    html: `<div style="display:flex;align-items:center;justify-content:center;width:34px;height:34px;border-radius:var(--r-full);background:${bg};color:${fg};border:2px solid var(--surface);">${svg}</div>`,
    iconSize: [34, 34],
    iconAnchor: [17, 34],
    popupAnchor: [0, -34],
  });
}

function FitBounds({ items }: { items: MapVenueItem[] }) {
  const map = useMap();
  useEffect(() => {
    const valid = items.filter((i) => Number.isFinite(i.latitude) && Number.isFinite(i.longitude) && (i.latitude !== 0 || i.longitude !== 0));
    const first = valid[0];
    if (!first) return;
    if (valid.length === 1) {
      map.setView([first.latitude, first.longitude], 14);
      return;
    }
    const bounds = valid.map((i) => [i.latitude, i.longitude] as [number, number]);
    map.fitBounds(bounds, { padding: [40, 40], maxZoom: 14 });
  }, [items, map]);
  return null;
}

export function VenueMap({ items, height = 'h-[480px]' }: { items: MapVenueItem[]; height?: string }) {
  const stadiumIcon = useMemo(() => createVenueIcon(false), []);
  const clubIcon = useMemo(() => createVenueIcon(true), []);

  const valid = items.filter((i) => Number.isFinite(i.latitude) && Number.isFinite(i.longitude) && (i.latitude !== 0 || i.longitude !== 0));
  const first = valid[0];
  const center: [number, number] = first ? [first.latitude, first.longitude] : DEFAULT_CENTER;

  return (
    <div className={`overflow-hidden rounded-xl border border-ink-100 shadow-card ${height}`}>
      <MapContainer center={center} zoom={12} className="h-full w-full" scrollWheelZoom>
        <TileLayer
          attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />
        <FitBounds items={valid} />
        {valid.map((item) => {
          const isClub = item.venueType === 'computer_club';
          const href = isClub ? `/clubs/${item.id}` : `/stadiums/${item.id}`;
          return (
            <Marker key={item.id} position={[item.latitude, item.longitude]} icon={isClub ? clubIcon : stadiumIcon}>
              <Popup>
                <div className="min-w-44 space-y-1.5">
                  <Link to={href} className="block text-sm font-semibold text-ink-900 hover:text-accent-ink">
                    {item.name}
                  </Link>
                  <p className="text-xs text-ink-500">{item.address}</p>
                  <div className="flex items-center justify-between pt-1">
                    <Stars value={item.averageRating} />
                    <span className="text-xs font-semibold text-brand-700">{formatMoney(item.pricePerHour)}{tr('/ч')}</span>
                  </div>
                  <Link
                    to={href}
                    className="mt-1 inline-block text-xs font-medium text-accent-ink hover:underline"
                  >
                    {tr('Открыть →')}
                  </Link>
                </div>
              </Popup>
            </Marker>
          );
        })}
      </MapContainer>
    </div>
  );
}

function ClickHandler({ onChange }: { onChange: (lat: number, lng: number) => void }) {
  useMapEvents({
    click(e) {
      onChange(Number(e.latlng.lat.toFixed(6)), Number(e.latlng.lng.toFixed(6)));
    },
  });
  return null;
}

export function CoordinatePicker({
  latitude,
  longitude,
  onChange,
  isClub = false,
}: {
  latitude: number;
  longitude: number;
  onChange: (lat: number, lng: number) => void;
  isClub?: boolean;
}) {
  const icon = useMemo(() => createVenueIcon(isClub), [isClub]);
  const hasCoords = Number.isFinite(latitude) && Number.isFinite(longitude) && (latitude !== 0 || longitude !== 0);
  const center: [number, number] = hasCoords ? [latitude, longitude] : DEFAULT_CENTER;

  return (
    <div className="space-y-1.5">
      <div className="h-64 overflow-hidden rounded-xl border border-ink-200">
        <MapContainer center={center} zoom={12} className="h-full w-full" scrollWheelZoom>
          <TileLayer
            attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
            url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
          />
          <ClickHandler onChange={onChange} />
          {hasCoords && <Marker position={[latitude, longitude]} icon={icon} />}
        </MapContainer>
      </div>
      <p className="text-xs text-ink-500">{tr('Кликните по карте, чтобы выбрать точные координаты объекта.')}</p>
    </div>
  );
}
