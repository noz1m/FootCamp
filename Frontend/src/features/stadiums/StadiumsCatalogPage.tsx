import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { List, LocateFixed, Map as MapIcon, MapPin, Search, SlidersHorizontal, X } from 'lucide-react';
import { stadiumsApi, type StadiumFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { formatMoney, formatNumber, plural } from '@/shared/lib/format';
import { amenityTypes, sportTypeNames } from '@/shared/lib/labels';
import { safeMediaUrl } from '@/shared/lib/url';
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
  Stars,
  useToast,
} from '@/shared/ui';
import { FavoriteButton } from '@/features/shared/FavoriteButton';
import { VenueMap } from '@/features/shared/VenueMap';

const DEFAULTS = {
  search: '',
  sportTypeId: '',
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

  const { data: sportTypes = [] } = useQuery({
    queryKey: queryKeys.sportTypes,
    queryFn: stadiumsApi.sportTypes,
    staleTime: 10 * 60_000,
  });

  const filter: StadiumFilter = {
    pageNumber: Number(url.page) || 1,
    pageSize: 12,
    search: debouncedSearch.trim() || undefined,
    sportTypeId: url.sportTypeId || undefined,
    minPrice: url.minPrice ? Number(url.minPrice) : undefined,
    maxPrice: url.maxPrice ? Number(url.maxPrice) : undefined,
    minRating: url.minRating ? Number(url.minRating) : undefined,
    amenities: url.amenity ? [url.amenity] : undefined,
    availableFrom: url.availableFrom ? new Date(url.availableFrom).toISOString() : undefined,
    availableTo: url.availableTo ? new Date(url.availableTo).toISOString() : undefined,
    latitude: geo?.lat,
    longitude: geo?.lng,
    radiusKm: geo?.radiusKm,
    sortBy: url.sortBy || 'rating',
    sortDescending: url.sortBy !== 'price' && url.sortBy !== 'distance',
  };

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.stadiums(filter),
    queryFn: () => stadiumsApi.list(filter),
  });

  const detectLocation = () => {
    if (!navigator.geolocation) {
      toast.error('Геолокация не поддерживается браузером');
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        setGeo({ lat: pos.coords.latitude, lng: pos.coords.longitude, radiusKm: 15 });
        setUrl({ sortBy: 'distance' });
        toast.success('Показаны ближайшие площадки в радиусе 15 км');
      },
      () => toast.error('Не удалось определить местоположение'),
    );
  };

  const resetFilters = () => {
    setGeo(null);
    setUrl({
      search: '',
      sportTypeId: '',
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
        title="Спортивные площадки"
        subtitle="Найдите стадион, зал или корт рядом с вами и забронируйте онлайн"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant={url.view === 'list' ? 'primary' : 'outline'}
              size="sm"
              icon={<List className="size-4" />}
              onClick={() => setUrl({ view: 'list' }, { resetPage: false })}
            >
              Список
            </Button>
            <Button
              variant={url.view === 'map' ? 'primary' : 'outline'}
              size="sm"
              icon={<MapIcon className="size-4" />}
              onClick={() => setUrl({ view: 'map' }, { resetPage: false })}
            >
              Карта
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
                placeholder="Поиск по названию или адресу..."
                value={url.search}
                onChange={(e) => setUrl({ search: e.target.value })}
              />
            </div>
            <Select
              aria-label="Вид спорта"
              className="md:w-48"
              value={url.sportTypeId}
              onChange={(e) => setUrl({ sportTypeId: e.target.value })}
            >
              <option value="">Все виды спорта</option>
              {sportTypes.map((st) => (
                <option key={st.id} value={st.id}>
                  {sportTypeNames[st.name.toLowerCase()] ?? st.name}
                </option>
              ))}
            </Select>
            <Select
              aria-label="Сортировка"
              className="md:w-48"
              value={url.sortBy}
              onChange={(e) => setUrl({ sortBy: e.target.value })}
            >
              <option value="rating">По рейтингу</option>
              <option value="price">Сначала дешевле</option>
              {geo && <option value="distance">По расстоянию</option>}
              <option value="created">Сначала новые</option>
            </Select>
            <Button variant="outline" icon={<LocateFixed className="size-4" />} onClick={detectLocation}>
              {geo ? 'Рядом ✓' : 'Рядом'}
            </Button>
            <Button variant="outline" icon={<SlidersHorizontal className="size-4" />} onClick={() => setFiltersOpen((v) => !v)}>
              Фильтры
            </Button>
          </div>

          {filtersOpen && (
            <div className="grid gap-3 border-t border-ink-100 pt-4 sm:grid-cols-2 lg:grid-cols-5">
              <Field label="Цена от (сум)">
                <Input type="number" min={0} placeholder="0" value={url.minPrice} onChange={(e) => setUrl({ minPrice: e.target.value })} />
              </Field>
              <Field label="Цена до (сум)">
                <Input type="number" min={0} placeholder="500000" value={url.maxPrice} onChange={(e) => setUrl({ maxPrice: e.target.value })} />
              </Field>
              <Field label="Мин. рейтинг">
                <Select value={url.minRating} onChange={(e) => setUrl({ minRating: e.target.value })}>
                  <option value="">Любой</option>
                  <option value="4.5">4.5+</option>
                  <option value="4">4.0+</option>
                  <option value="3">3.0+</option>
                </Select>
              </Field>
              <Field label="Удобства">
                <Select value={url.amenity} onChange={(e) => setUrl({ amenity: e.target.value })}>
                  <option value="">Любые</option>
                  {Object.entries(amenityTypes).map(([k, v]) => (
                    <option key={k} value={k}>
                      {v}
                    </option>
                  ))}
                </Select>
              </Field>
              <Field label="Свободно с">
                <Input type="datetime-local" value={url.availableFrom} onChange={(e) => setUrl({ availableFrom: e.target.value })} />
              </Field>
              <Field label="Свободно до">
                <Input type="datetime-local" value={url.availableTo} onChange={(e) => setUrl({ availableTo: e.target.value })} />
              </Field>
              <div className="flex items-end">
                <Button variant="ghost" size="sm" icon={<X className="size-4" />} onClick={resetFilters}>
                  Сбросить фильтры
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
          title="Площадки не найдены"
          description="Попробуйте изменить параметры поиска или сбросить фильтры."
          action={
            <Button variant="outline" size="sm" onClick={resetFilters}>
              Сбросить фильтры
            </Button>
          }
        />
      ) : url.view === 'map' ? (
        <VenueMap items={data.items} height="h-[560px]" />
      ) : (
        <div className="space-y-6">
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {data.items.map((s) => {
              const href = s.venueType === 'computer_club' ? `/clubs/${s.id}` : `/stadiums/${s.id}`;
              const cover = safeMediaUrl(s.photoUrls[0]);
              return (
                <Card key={s.id} className="group flex flex-col overflow-hidden transition-shadow hover:shadow-pop">
                  <Link to={href} className="relative aspect-[16/10] bg-ink-100">
                    {cover ? (
                      <img src={cover} alt={s.name} loading="lazy" className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105" />
                    ) : (
                      <div className="flex h-full items-center justify-center text-sm text-ink-500">Нет фото</div>
                    )}
                    <div className="absolute left-3 top-3 flex gap-1.5">
                      {s.sportTypeName && (
                        <Badge tone="success" className="bg-white/90 text-ink-900">
                          {sportTypeNames[s.sportTypeName.toLowerCase()] ?? s.sportTypeName}
                        </Badge>
                      )}
                      {s.discountPercentage > 0 && <Badge tone="danger">-{s.discountPercentage}%</Badge>}
                    </div>
                    <div className="absolute right-3 top-3">
                      <FavoriteButton stadiumId={s.id} compact />
                    </div>
                  </Link>
                  <CardBody className="flex flex-1 flex-col gap-2">
                    <Link to={href} className="line-clamp-1 text-base font-semibold text-ink-900 hover:text-brand-600">
                      {s.name}
                    </Link>
                    <p className="flex items-center gap-1 text-sm text-ink-500">
                      <MapPin className="size-4 shrink-0" />
                      <span className="truncate">{s.address}</span>
                      {s.distanceKm !== null && s.distanceKm !== undefined && (
                        <span className="shrink-0 text-xs font-medium text-brand-700">({formatNumber(s.distanceKm, 1)} км)</span>
                      )}
                    </p>
                    <div className="mt-auto flex items-center justify-between border-t border-ink-100 pt-3">
                      <div className="flex items-center gap-1.5">
                        <Stars value={s.averageRating} />
                        <span className="text-xs text-ink-500">
                          {s.totalReviews > 0 ? `${s.totalReviews} ${plural(s.totalReviews, ['отзыв', 'отзыва', 'отзывов'])}` : 'Новый'}
                        </span>
                      </div>
                      <span className="text-sm font-bold text-brand-700">{formatMoney(s.pricePerHour)}/ч</span>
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
