import { useEffect, useRef } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Clock, ExternalLink, MapPin, Navigation, Star, X } from 'lucide-react';
import { clubsApi, stadiumsApi, type GetStadiumDTOs, type GetStadiumScheduleDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { tr } from '@/shared/i18n/tr';
import { formatMoney, formatNumber } from '@/shared/lib/format';
import { amenityTypes, sportTypeNames } from '@/shared/lib/labels';
import { venueCover } from '@/shared/lib/photos';
import { VenueMedia } from '@/features/shared/VenueMedia';
import { Badge, Button, ButtonLink, Stars, Tabs } from '@/shared/ui';
import { ReviewSection } from '@/features/shared/ReviewSection';
import { QuickBook } from './QuickBook';
import { kindOf } from './geo';

export type PanelTab = 'info' | 'book' | 'reviews';

const hhmm = (t: string) => t.slice(0, 5);

/** «Сегодня 08:00–23:00» / «Сегодня закрыто» / null, если расписание не задано */
function todayHours(schedules: GetStadiumScheduleDTOs[]): { open: boolean; text: string } | null {
  if (schedules.length === 0) return null;
  const today = schedules.filter((s) => s.dayOfWeek === new Date().getDay());
  if (today.length === 0) return { open: false, text: tr('Сегодня закрыто') };
  return { open: true, text: tr('Сегодня {0}', today.map((s) => `${hhmm(s.openTime)}–${hhmm(s.closeTime)}`).join(', ')) };
}

export function VenuePanel({
  venue,
  tab,
  onTab,
  onClose,
  distanceKm,
}: {
  venue: GetStadiumDTOs;
  tab: PanelTab;
  onTab: (tab: PanelTab) => void;
  onClose: () => void;
  distanceKm: number | null;
}) {
  const isClub = kindOf(venue) === 'esports';
  const headingRef = useRef<HTMLHeadingElement>(null);

  // полные данные (у клуба — ПК и игры); пока грузятся — показываем то, что уже есть из списка
  const stadiumQuery = useQuery({
    queryKey: queryKeys.stadium(venue.id),
    queryFn: () => stadiumsApi.get(venue.id),
    enabled: !isClub,
  });
  const clubQuery = useQuery({
    queryKey: queryKeys.club(venue.id),
    queryFn: () => clubsApi.get(venue.id),
    enabled: isClub,
  });
  const club = clubQuery.data;
  const details: GetStadiumDTOs = isClub
    ? {
        ...venue,
        ...(club && {
          description: club.description,
          photoUrls: club.photoUrls,
          amenities: club.amenities,
          schedules: club.schedules,
          averageRating: club.averageRating,
          totalReviews: club.totalReviews,
          pricePerHour: club.pricePerHour,
          fullVenuePricePerHour: club.fullVenuePricePerHour,
        }),
      }
    : (stadiumQuery.data ?? venue);

  // фокус на заголовок при открытии другой карточки — для клавиатуры и скринридеров
  useEffect(() => {
    headingRef.current?.focus({ preventScroll: true });
  }, [venue.id]);

  const cover = venueCover(details);
  const hours = todayHours(details.schedules ?? []);
  const sport = venue.sportTypeName ? (sportTypeNames[venue.sportTypeName.toLowerCase()] ?? venue.sportTypeName) : null;
  const detailsHref = isClub ? `/clubs/${venue.id}` : `/stadiums/${venue.id}`;
  const routeHref = `https://www.openstreetmap.org/directions?to=${venue.latitude}%2C${venue.longitude}`;

  return (
    <article className="flex h-full flex-col" aria-labelledby="venue-panel-title">
      <VenueMedia cover={cover} eager className="h-44 shrink-0 sm:h-48">
        <button
          type="button"
          onClick={onClose}
          className="absolute right-3 top-3 flex size-11 items-center justify-center rounded-full bg-surface text-ink hover:bg-surface-2"
          aria-label={tr('Закрыть карточку')}
        >
          <X className="size-5" aria-hidden />
        </button>
        <span className="chip mono absolute bottom-3 left-3 !min-h-0 !border-0 !px-2 !py-1 !text-[11px] [background:var(--surface)] [color:var(--ink)]">
          {isClub ? tr('Киберспорт · {0} ПК', club?.totalPCs ?? '—') : `${tr('Спорт')}${sport ? ` · ${sport}` : ''}`}
        </span>
      </VenueMedia>

      <div className="space-y-3 px-5 pt-4">
        <h2 id="venue-panel-title" ref={headingRef} tabIndex={-1} className="text-xl font-extrabold leading-tight text-ink outline-none">
          {venue.name}
        </h2>
        <button type="button" onClick={() => onTab('reviews')} className="flex min-h-11 items-center gap-2 text-sm hover:underline">
          <Stars value={details.averageRating} />
          <span className="mono text-ink">{details.averageRating > 0 ? formatNumber(details.averageRating, 1) : '—'}</span>
          <span className="text-muted">· {tr('Отзывов: {0}', details.totalReviews)}</span>
        </button>
        <p className="flex items-start gap-2 text-sm text-ink-2">
          <MapPin className="mt-0.5 size-4 shrink-0 text-muted" aria-hidden />
          <span>
            {details.address}
            {details.city ? `, ${details.city}` : ''}
            {distanceKm !== null && <span className="mono text-muted"> · {tr('{0} км', formatNumber(distanceKm, 1))}</span>}
          </span>
        </p>
        {hours && (
          <p className="flex items-center gap-2 text-sm">
            <Clock className="size-4 shrink-0 text-muted" aria-hidden />
            <Badge tone={hours.open ? 'success' : 'neutral'} dot>
              {hours.text}
            </Badge>
          </p>
        )}

        <div className="grid grid-cols-2 gap-2">
          <div className="rounded-lg bg-surface-2 p-3">
            <p className="label text-muted">{isClub ? tr('ПК / час') : tr('Цена / час')}</p>
            <p className="mono mt-1 text-lg text-ink">{formatMoney(details.pricePerHour)}</p>
          </div>
          <div className="rounded-lg bg-surface-2 p-3">
            <p className="label text-muted">{isClub ? tr('Свободно сейчас') : tr('Вместимость')}</p>
            <p className="mono mt-1 text-lg text-ink">
              {isClub ? (club ? `${club.availablePCs}/${club.totalPCs}` : '…') : tr('{0} чел.', details.capacity)}
            </p>
          </div>
        </div>

        <div className="grid grid-cols-[minmax(0,1fr)_auto_auto] gap-2">
          <Button className="min-w-0 !px-4" onClick={() => onTab('book')}>
            {tr('Забронировать')}
          </Button>
          <ButtonLink to={detailsHref} variant="secondary" className="!px-4" aria-label={tr('Подробнее о {0}', venue.name)}>
            {tr('Подробнее')}
          </ButtonLink>
          <a href={routeHref} target="_blank" rel="noopener noreferrer" className="btn btn-ghost !px-3" aria-label={tr('Маршрут (откроется OpenStreetMap)')} title={tr('Маршрут')}>
            <Navigation className="size-4" aria-hidden />
          </a>
        </div>
      </div>

      <Tabs
        className="mt-3 px-5"
        value={tab}
        onChange={onTab}
        items={[
          { value: 'info', label: tr('Обзор') },
          { value: 'book', label: tr('Бронь') },
          { value: 'reviews', label: tr('Отзывы'), count: details.totalReviews },
        ]}
      />

      <div className="flex-1 px-5 py-4">
        {tab === 'info' && (
          <div className="space-y-4 text-sm">
            <p className="whitespace-pre-line leading-relaxed text-ink-2">{details.description || tr('Описание не указано.')}</p>
            {club && club.games.length > 0 && (
              <div>
                <p className="label mb-2 text-muted">{tr('Игры')}</p>
                <div className="flex flex-wrap gap-1.5">
                  {club.games.map((g) => (
                    <span key={g.id} className="chip !min-h-0 !py-1">
                      {g.gameName}
                    </span>
                  ))}
                </div>
              </div>
            )}
            {details.amenities.length > 0 && (
              <div>
                <p className="label mb-2 text-muted">{tr('Удобства')}</p>
                <ul className="space-y-1">
                  {details.amenities.map((a) => (
                    <li key={a.id} className="flex justify-between gap-2 text-ink-2">
                      <span>{amenityTypes[a.amenityType] ?? a.amenityType}</span>
                      <span className="mono text-muted">{a.additionalPrice > 0 ? `+${formatMoney(a.additionalPrice)}` : tr('Бесплатно')}</span>
                    </li>
                  ))}
                </ul>
              </div>
            )}
            {details.freeCancellationHours > 0 && (
              <p className="text-muted">
                {tr('Бесплатная отмена за {0} ч. до начала (возврат {1}%)', details.freeCancellationHours, details.refundPercentage)}
              </p>
            )}
            <Link to={detailsHref} className="link-accent inline-flex min-h-11 items-center gap-1">
              {tr('Полная страница объекта')} <ExternalLink className="size-3.5" aria-hidden />
            </Link>
          </div>
        )}
        {tab === 'book' && <QuickBook venue={details} />}
        {tab === 'reviews' && (
          <div className="map-reviews">
            {details.totalReviews === 0 && (
              <p className="mb-3 flex items-center gap-2 text-sm text-muted">
                <Star className="size-4" aria-hidden /> {tr('Станьте первым, кто поделится впечатлениями после посещения.')}
              </p>
            )}
            <ReviewSection stadiumId={venue.id} ownerId={venue.ownerId} isClub={isClub} />
          </div>
        )}
      </div>
    </article>
  );
}
