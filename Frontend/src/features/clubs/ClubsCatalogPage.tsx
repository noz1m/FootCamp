import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Gamepad2, List, Map as MapIcon, MapPin, Monitor, Search, SlidersHorizontal, X } from 'lucide-react';
import { clubsApi, type StadiumFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { formatMoney } from '@/shared/lib/format';
import { workstationTypes } from '@/shared/lib/labels';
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
} from '@/shared/ui';
import { FavoriteButton } from '@/features/shared/FavoriteButton';
import { VenueMap } from '@/features/shared/VenueMap';

const DEFAULTS = {
  search: '',
  game: '',
  workstationType: '',
  minPrice: '',
  maxPrice: '',
  minRamGb: '',
  gpu: '',
  minRating: '',
  sortBy: 'rating',
  view: 'list',
  page: '1',
};

export function ClubsCatalogPage() {
  const [url, setUrl] = useUrlState(DEFAULTS);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const debouncedSearch = useDebounce(url.search, 300);

  const filter: StadiumFilter = {
    pageNumber: Number(url.page) || 1,
    pageSize: 12,
    search: debouncedSearch.trim() || undefined,
    game: url.game.trim() || undefined,
    workstationType: url.workstationType || undefined,
    minPrice: url.minPrice ? Number(url.minPrice) : undefined,
    maxPrice: url.maxPrice ? Number(url.maxPrice) : undefined,
    minRamGb: url.minRamGb ? Number(url.minRamGb) : undefined,
    gpu: url.gpu.trim() || undefined,
    minRating: url.minRating ? Number(url.minRating) : undefined,
    sortBy: url.sortBy || 'rating',
    sortDescending: url.sortBy !== 'price',
  };

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.clubs(filter),
    queryFn: () => clubsApi.list(filter),
  });

  const reset = () =>
    setUrl({ search: '', game: '', workstationType: '', minPrice: '', maxPrice: '', minRamGb: '', gpu: '', minRating: '', sortBy: 'rating' });

  return (
    <Container className="pb-12">
      <PageHeader
        title="Компьютерные клубы"
        subtitle="Выбирайте клуб по характеристикам ПК, установленным играм и бронируйте конкретные места на схеме зала"
        actions={
          <div className="flex gap-2">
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
                placeholder="Поиск клуба по названию или адресу..."
                value={url.search}
                onChange={(e) => setUrl({ search: e.target.value })}
              />
            </div>
            <Input
              className="md:w-44"
              placeholder="Игра (CS2, Dota 2...)"
              value={url.game}
              onChange={(e) => setUrl({ game: e.target.value })}
            />
            <Select
              aria-label="Тип мест"
              className="md:w-44"
              value={url.workstationType}
              onChange={(e) => setUrl({ workstationType: e.target.value })}
            >
              <option value="">Любые места</option>
              {Object.entries(workstationTypes).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
            <Button variant="outline" icon={<SlidersHorizontal className="size-4" />} onClick={() => setFiltersOpen((v) => !v)}>
              Железо и цена
            </Button>
          </div>

          {filtersOpen && (
            <div className="grid gap-3 border-t border-ink-100 pt-4 sm:grid-cols-2 lg:grid-cols-5">
              <Field label="Видеокарта (GPU)">
                <Input placeholder="RTX 4070" value={url.gpu} onChange={(e) => setUrl({ gpu: e.target.value })} />
              </Field>
              <Field label="Мин. RAM (ГБ)">
                <Select value={url.minRamGb} onChange={(e) => setUrl({ minRamGb: e.target.value })}>
                  <option value="">Любая</option>
                  <option value="16">16+ ГБ</option>
                  <option value="32">32+ ГБ</option>
                  <option value="64">64+ ГБ</option>
                </Select>
              </Field>
              <Field label="Цена от (сум)">
                <Input type="number" min={0} value={url.minPrice} onChange={(e) => setUrl({ minPrice: e.target.value })} />
              </Field>
              <Field label="Цена до (сум)">
                <Input type="number" min={0} value={url.maxPrice} onChange={(e) => setUrl({ maxPrice: e.target.value })} />
              </Field>
              <div className="flex items-end">
                <Button variant="ghost" size="sm" icon={<X className="size-4" />} onClick={reset}>
                  Сбросить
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
          title="Компьютерные клубы не найдены"
          action={
            <Button variant="outline" size="sm" onClick={reset}>
              Сбросить фильтры
            </Button>
          }
        />
      ) : url.view === 'map' ? (
        <VenueMap items={data.items.map((c) => ({ ...c, venueType: 'computer_club' }))} height="h-[560px]" />
      ) : (
        <div className="space-y-6">
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {data.items.map((club) => {
              const cover = safeMediaUrl(club.photoUrls[0]);
              return (
                <Card key={club.id} className="group flex flex-col overflow-hidden transition-shadow hover:shadow-pop">
                  <Link to={`/clubs/${club.id}`} className="relative aspect-[16/10] bg-ink-100">
                    {cover ? (
                      <img src={cover} alt={club.name} loading="lazy" className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105" />
                    ) : (
                      <div className="flex h-full items-center justify-center text-ink-400">
                        <Gamepad2 className="size-10" />
                      </div>
                    )}
                    <div className="absolute left-3 top-3 flex gap-1.5">
                      {club.vipZoneAvailable && <Badge tone="warning">VIP</Badge>}
                      {club.consoleZoneAvailable && <Badge tone="info">Console</Badge>}
                    </div>
                    <div className="absolute right-3 top-3">
                      <FavoriteButton stadiumId={club.id} compact />
                    </div>
                  </Link>
                  <CardBody className="flex flex-1 flex-col gap-2">
                    <Link to={`/clubs/${club.id}`} className="line-clamp-1 text-base font-semibold text-ink-900 hover:text-brand-600">
                      {club.name}
                    </Link>
                    <p className="flex items-center gap-1 text-sm text-ink-500">
                      <MapPin className="size-4 shrink-0" />
                      <span className="truncate">{club.address}</span>
                    </p>
                    <div className="flex items-center gap-3 text-xs text-ink-600">
                      <span className="inline-flex items-center gap-1">
                        <Monitor className="size-3.5" />
                        {club.availablePCs} / {club.totalPCs} ПК
                      </span>
                      {club.games.length > 0 && (
                        <span className="truncate text-ink-500">
                          {club.games
                            .slice(0, 3)
                            .map((g) => g.gameName)
                            .join(', ')}
                        </span>
                      )}
                    </div>
                    <div className="mt-auto flex items-center justify-between border-t border-ink-100 pt-3">
                      <Stars value={club.averageRating} />
                      <span className="text-sm font-bold text-brand-700">от {formatMoney(club.pricePerHour)}/ч</span>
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
