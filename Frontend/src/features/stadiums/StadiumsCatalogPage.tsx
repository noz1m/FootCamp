import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { List, LocateFixed, Map as MapIcon, MapPin, Search, SlidersHorizontal, Users, X } from 'lucide-react';
import { stadiumsApi, type StadiumFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { formatMoney, formatNumber, plural } from '@/shared/lib/format';
import { amenityTypes, sportTypeNames } from '@/shared/lib/labels';
import { venueCover } from '@/shared/lib/photos';
import {
  Badge,
  Button,
  Card,
  CardBody,
  Container,
  EmptyState,
  ErrorState,
  Field,
  Input,
  PageHeader,
  Pagination,
  Select,
  Spinner,
  useToast,
} from '@/shared/ui';
import { FavoriteButton } from '@/features/shared/FavoriteButton';
import { VenueMap } from '@/features/shared/VenueMap';
import { VenueMedia } from '@/features/shared/VenueMedia';
import { tr } from '@/shared/i18n/tr';

const DEFAULTS = {
  search: '',
  sportTypeId: '',
  /** вид спорта по имени (football…) — так подтема вселенной задаёт фильтр в ссылке */
  sport: '',
  minPrice: '',
  maxPrice: '',
  minRating: '',
  amenity: '',
  availableFrom: '',
  availableTo: '',
  sortBy: 'rating',
  view: 'list',
  page: '1',
};

export function StadiumsCatalogPage() {
  const [url, setUrl] = useUrlState(DEFAULTS);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [geo, setGeo] = useState<{ lat: number; lng: number; radiusKm: number } | null>(null);
  const debouncedSearch = useDebounce(url.search, 300);
  const toast = useToast();

  const { data: sportTypes = [], isLoading: sportTypesLoading } = useQuery({
    queryKey: queryKeys.sportTypes,
    queryFn: stadiumsApi.sportTypes,
    staleTime: 10 * 60_000,
  });
  const sportTypeId = url.sportTypeId || (url.sport ? (sportTypes.find((st) => st.name.toLowerCase() === url.sport)?.id ?? '') : '');

  const filter: StadiumFilter = {
    pageNumber: Number(url.page) || 1,
    pageSize: 12,
    search: debouncedSearch.trim() || undefined,
    sportTypeId: sportTypeId || undefined,
    minPrice: url.minPrice ? Number(url.minPrice) : undefined,
    maxPrice: url.maxPrice ? Number(url.maxPrice) : undefined,
    minRating: url.minRating ? Number(url.minRating) : undefined,
    amenities: url.amenity ? [url.amenity] : undefined,
    availableFrom: url.availableFrom ? new Date(url.availableFrom).toISOString() : undefined,
    availableTo: url.availableTo ? new Date(url.availableTo).toISOString() : undefined,
    latitude: geo?.lat,
    longitude: geo?.lng,
    radiusKm: geo?.radiusKm,
    // раздел «Спорт» — только спортивные площадки (клубы живут в «Киберспорте»)
    venueType: 'stadium',
    sortBy: url.sortBy || 'rating',
    sortDescending: url.sortBy !== 'price' && url.sortBy !== 'distance',
  };

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.stadiums(filter),
    queryFn: () => stadiumsApi.list(filter),
    enabled: !url.sport || !sportTypesLoading,
  });

  const detectLocation = () => {
    if (!navigator.geolocation) {
      toast.error(tr('Геолокация не поддерживается браузером'));
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        setGeo({ lat: pos.coords.latitude, lng: pos.coords.longitude, radiusKm: 15 });
        setUrl({ sortBy: 'distance' });
        toast.success(tr('Показаны ближайшие площадки в радиусе 15 км'));
      },
      () => toast.error(tr('Не удалось определить местоположение')),
    );
  };

  const resetFilters = () => {
    setGeo(null);
    setUrl({
      search: '',
      sportTypeId: '',
      sport: '',
      minPrice: '',
      maxPrice: '',
      minRating: '',
      amenity: '',
      availableFrom: '',
      availableTo: '',
      sortBy: 'rating',
    });
  };

  return (
    <Container className="pb-12">
      <PageHeader
        title={tr('Спортивные площадки')}
        eyebrow={data ? tr('{0} площадок в каталоге', data.totalRecords) : tr('Каталог')}
        subtitle={tr('Найдите стадион, зал или корт рядом с вами и забронируйте онлайн')}
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant={url.view === 'list' ? 'primary' : 'ghost'}
              size="sm"
              icon={<List className="size-4" />}
              onClick={() => setUrl({ view: 'list' }, { resetPage: false })}
            >
              {tr('Список')}
            </Button>
            <Button
              variant={url.view === 'map' ? 'primary' : 'ghost'}
              size="sm"
              icon={<MapIcon className="size-4" />}
              onClick={() => setUrl({ view: 'map' }, { resetPage: false })}
            >
              {tr('Карта')}
            </Button>
          </div>
        }
      />

      <Card className="mb-6">
        <CardBody className="space-y-4">
          <div className="flex flex-col gap-3 md:flex-row">
            <div className="relative flex-1">
              <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-ink-500" />
              <Input
                className="pl-9"
                placeholder={tr('Поиск по названию или адресу...')}
                value={url.search}
                onChange={(e) => setUrl({ search: e.target.value })}
              />
            </div>
            <Select
              aria-label={tr('Вид спорта')}
              className="md:w-48"
              value={sportTypeId}
              onChange={(e) => setUrl({ sportTypeId: e.target.value, sport: '' })}
            >
              <option value="">{tr('Все виды спорта')}</option>
              {sportTypes.map((st) => (
                <option key={st.id} value={st.id}>
                  {sportTypeNames[st.name.toLowerCase()] ?? st.name}
                </option>
              ))}
            </Select>
            <Select
              aria-label={tr('Сортировка')}
              className="md:w-48"
              value={url.sortBy}
              onChange={(e) => setUrl({ sortBy: e.target.value })}
            >
              <option value="rating">{tr('По рейтингу')}</option>
              <option value="price">{tr('Сначала дешевле')}</option>
              {geo && <option value="distance">{tr('По расстоянию')}</option>}
              <option value="created">{tr('Сначала новые')}</option>
            </Select>
            <Button variant="outline" icon={<LocateFixed className="size-4" />} onClick={detectLocation}>
              {geo ? tr('Рядом ✓') : tr('Рядом')}
            </Button>
            <Button variant="outline" icon={<SlidersHorizontal className="size-4" />} onClick={() => setFiltersOpen((v) => !v)}>
              {tr('Фильтры')}
            </Button>
          </div>

          {filtersOpen && (
            <div className="grid gap-3 border-t border-ink-100 pt-4 sm:grid-cols-2 lg:grid-cols-5">
              <Field label={tr('Цена от (сум)')}>
                <Input type="number" min={0} placeholder="0" value={url.minPrice} onChange={(e) => setUrl({ minPrice: e.target.value })} />
              </Field>
              <Field label={tr('Цена до (сум)')}>
                <Input type="number" min={0} placeholder="500000" value={url.maxPrice} onChange={(e) => setUrl({ maxPrice: e.target.value })} />
              </Field>
              <Field label={tr('Мин. рейтинг')}>
                <Select value={url.minRating} onChange={(e) => setUrl({ minRating: e.target.value })}>
                  <option value="">{tr('Любой')}</option>
                  <option value="4.5">4.5+</option>
                  <option value="4">4.0+</option>
                  <option value="3">3.0+</option>
                </Select>
              </Field>
              <Field label={tr('Удобства')}>
                <Select value={url.amenity} onChange={(e) => setUrl({ amenity: e.target.value })}>
                  <option value="">{tr('Любые')}</option>
                  {Object.entries(amenityTypes).map(([k, v]) => (
                    <option key={k} value={k}>
                      {v}
                    </option>
                  ))}
                </Select>
              </Field>
              <Field label={tr('Свободно с')}>
                <Input type="datetime-local" value={url.availableFrom} onChange={(e) => setUrl({ availableFrom: e.target.value })} />
              </Field>
              <Field label={tr('Свободно до')}>
                <Input type="datetime-local" value={url.availableTo} onChange={(e) => setUrl({ availableTo: e.target.value })} />
              </Field>
              <div className="flex items-end">
                <Button variant="ghost" size="sm" icon={<X className="size-4" />} onClick={resetFilters}>
                  {tr('Сбросить фильтры')}
                </Button>
              </div>
            </div>
          )}
        </CardBody>
      </Card>

      {isLoading ? (
        <div className="flex justify-center py-16">
          <Spinner size="lg" />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          title={tr('Площадки не найдены')}
          description={tr('Попробуйте изменить параметры поиска или сбросить фильтры.')}
          action={
            <Button variant="outline" size="sm" onClick={resetFilters}>
              {tr('Сбросить фильтры')}
            </Button>
          }
        />
      ) : url.view === 'map' ? (
        <VenueMap items={data.items} height="h-[560px]" />
      ) : (
        <div className="space-y-6">
          <div className="stagger grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {data.items.map((s) => {
              const href = s.venueType === 'computer_club' ? `/clubs/${s.id}` : `/stadiums/${s.id}`;
              const sport = s.sportTypeName ? (sportTypeNames[s.sportTypeName.toLowerCase()] ?? s.sportTypeName) : null;
              return (
                <Card key={s.id} className="lift group relative flex flex-col overflow-hidden">
                  <Link to={href} className="block" tabIndex={-1} aria-hidden>
                    <VenueMedia cover={venueCover(s)} className="aspect-[16/10]">
                      <div className="absolute left-3 top-3 flex gap-1.5">
                        {sport && <span className="photo-chip">{sport}</span>}
                        {s.discountPercentage > 0 && <Badge tone="danger">-{s.discountPercentage}%</Badge>}
                      </div>
                      <span className="price-tag absolute bottom-3 left-3">
                        {formatMoney(s.pricePerHour)}
                        <span className="text-xs opacity-80">{tr('/ч')}</span>
                      </span>
                    </VenueMedia>
                  </Link>
                  <div className="absolute right-3 top-3 z-[2]">
                    <FavoriteButton stadiumId={s.id} compact />
                  </div>
                  <CardBody className="flex flex-1 flex-col gap-2">
                    <div className="flex items-start justify-between gap-3">
                      <Link to={href} className="line-clamp-1 text-lg font-extrabold text-ink hover:text-accent-ink">
                        {s.name}
                      </Link>
                      <span className="mono shrink-0 text-sm text-ink">★ {s.averageRating > 0 ? formatNumber(s.averageRating, 1) : '—'}</span>
                    </div>
                    <p className="flex items-center gap-1.5 text-sm text-muted">
                      <MapPin className="size-4 shrink-0" />
                      <span className="truncate">
                        {s.address}
                        {s.city ? `, ${s.city}` : ''}
                      </span>
                      {s.distanceKm !== null && s.distanceKm !== undefined && (
                        <span className="shrink-0 text-xs font-medium text-accent-ink">({formatNumber(s.distanceKm, 1)} {tr('км)')})</span>
                      )}
                    </p>
                    <div className="mt-auto flex items-center justify-between gap-3 border-t border-rule-soft pt-3 text-sm">
                      <span className="flex items-center gap-1.5 text-muted">
                        <Users className="size-4" aria-hidden />
                        {tr('До {0} чел.', s.capacity)}
                      </span>
                      <span className="text-muted">
                        {s.totalReviews > 0 ? `${s.totalReviews} ${plural(s.totalReviews, [tr('отзыв'), tr('отзыва'), tr('отзывов')])}` : tr('Новый')}
                      </span>
                    </div>
                  </CardBody>
                </Card>
              );
            })}
          </div>
          <Pagination
            page={Number(url.page) || 1}
            totalPages={data.totalPages}
            onChange={(p) => setUrl({ page: String(p) }, { resetPage: false })}
          />
        </div>
      )}
    </Container>
  );
}
