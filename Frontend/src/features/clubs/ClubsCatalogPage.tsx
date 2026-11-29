import { useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { List, Map as MapIcon, MapPin, Monitor, Search, SlidersHorizontal, X } from 'lucide-react';
import { clubsApi, type StadiumFilter } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useDebounce } from '@/shared/hooks/useDebounce';
import { useUrlState } from '@/shared/hooks/useUrlState';
import { formatMoney, formatNumber } from '@/shared/lib/format';
import { workstationTypes } from '@/shared/lib/labels';
import { venueCover } from '@/shared/lib/photos';
import {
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
} from '@/shared/ui';
import { FavoriteButton } from '@/features/shared/FavoriteButton';
import { VenueMap } from '@/features/shared/VenueMap';
import { VenueMedia } from '@/features/shared/VenueMedia';
import { tr } from '@/shared/i18n/tr';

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
        title={tr('Компьютерные клубы')}
        eyebrow={data ? tr('{0} клубов в каталоге', data.totalRecords) : tr('Каталог')}
        subtitle={tr('Выбирайте клуб по характеристикам ПК, установленным играм и бронируйте конкретные места на схеме зала')}
        actions={
          <div className="flex gap-2">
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
                placeholder={tr('Поиск клуба по названию или адресу...')}
                value={url.search}
                onChange={(e) => setUrl({ search: e.target.value })}
              />
            </div>
            <Input
              className="md:w-44"
              placeholder={tr('Игра (CS2, Dota 2...)')}
              value={url.game}
              onChange={(e) => setUrl({ game: e.target.value })}
            />
            <Select
              aria-label={tr('Тип мест')}
              className="md:w-44"
              value={url.workstationType}
              onChange={(e) => setUrl({ workstationType: e.target.value })}
            >
              <option value="">{tr('Любые места')}</option>
              {Object.entries(workstationTypes).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
            <Button variant="outline" icon={<SlidersHorizontal className="size-4" />} onClick={() => setFiltersOpen((v) => !v)}>
              {tr('Железо и цена')}
            </Button>
          </div>

          {filtersOpen && (
            <div className="grid gap-3 border-t border-ink-100 pt-4 sm:grid-cols-2 lg:grid-cols-5">
              <Field label={tr('Видеокарта (GPU)')}>
                <Input placeholder="RTX 4070" value={url.gpu} onChange={(e) => setUrl({ gpu: e.target.value })} />
              </Field>
              <Field label={tr('Мин. RAM (ГБ)')}>
                <Select value={url.minRamGb} onChange={(e) => setUrl({ minRamGb: e.target.value })}>
                  <option value="">{tr('Любая')}</option>
                  <option value="16">{tr('16+ ГБ')}</option>
                  <option value="32">{tr('32+ ГБ')}</option>
                  <option value="64">{tr('64+ ГБ')}</option>
                </Select>
              </Field>
              <Field label={tr('Цена от (сум)')}>
                <Input type="number" min={0} value={url.minPrice} onChange={(e) => setUrl({ minPrice: e.target.value })} />
              </Field>
              <Field label={tr('Цена до (сум)')}>
                <Input type="number" min={0} value={url.maxPrice} onChange={(e) => setUrl({ maxPrice: e.target.value })} />
              </Field>
              <div className="flex items-end">
                <Button variant="ghost" size="sm" icon={<X className="size-4" />} onClick={reset}>
                  {tr('Сбросить')}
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
          title={tr('Компьютерные клубы не найдены')}
          action={
            <Button variant="outline" size="sm" onClick={reset}>
              {tr('Сбросить фильтры')}
            </Button>
          }
        />
      ) : url.view === 'map' ? (
        <VenueMap items={data.items.map((c) => ({ ...c, venueType: 'computer_club' }))} height="h-[560px]" />
      ) : (
        <div className="space-y-6">
          <div className="stagger grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {data.items.map((club) => {
              const free = club.totalPCs > 0 ? club.availablePCs / club.totalPCs : 0;
              return (
                <Card key={club.id} className="lift group relative flex flex-col overflow-hidden">
                  <Link to={`/clubs/${club.id}`} className="block" tabIndex={-1} aria-hidden>
                    <VenueMedia cover={venueCover({ ...club, venueType: 'computer_club' })} className="aspect-[16/10]">
                      <div className="absolute left-3 top-3 flex gap-1.5">
                        {club.vipZoneAvailable && <span className="photo-chip">VIP</span>}
                        {club.consoleZoneAvailable && <span className="photo-chip">Console</span>}
                      </div>
                      <span className="price-tag absolute bottom-3 left-3">
                        {tr('от')} {formatMoney(club.pricePerHour)}
                        <span className="text-xs opacity-80">{tr('/ч')}</span>
                      </span>
                    </VenueMedia>
                  </Link>
                  <div className="absolute right-3 top-3 z-[2]">
                    <FavoriteButton stadiumId={club.id} compact />
                  </div>
                  <CardBody className="flex flex-1 flex-col gap-2">
                    <div className="flex items-start justify-between gap-3">
                      <Link to={`/clubs/${club.id}`} className="line-clamp-1 text-lg font-extrabold text-ink hover:text-accent-ink">
                        {club.name}
                      </Link>
                      <span className="mono shrink-0 text-sm text-ink">★ {club.averageRating > 0 ? formatNumber(club.averageRating, 1) : '—'}</span>
                    </div>
                    <p className="flex items-center gap-1.5 text-sm text-muted">
                      <MapPin className="size-4 shrink-0" />
                      <span className="truncate">{club.address}</span>
                    </p>
                    {club.games.length > 0 && (
                      <div className="flex flex-wrap gap-1.5">
                        {club.games.slice(0, 4).map((g) => (
                          <span key={g.id} className="chip !min-h-0 !px-2 !py-0.5 !text-[11px]">
                            {g.gameName}
                          </span>
                        ))}
                      </div>
                    )}
                    <div className="mt-auto space-y-2 border-t border-rule-soft pt-3">
                      <div className="flex items-center justify-between text-sm">
                        <span className="inline-flex items-center gap-1.5 text-muted">
                          <Monitor className="size-4" aria-hidden />
                          {tr('Свободно сейчас')}
                        </span>
                        <span className="mono text-ink">
                          {club.availablePCs}/{club.totalPCs} {tr('ПК')}
                        </span>
                      </div>
                      <div className="meter" aria-hidden>
                        <span style={{ width: `${Math.round(free * 100)}%` }} />
                      </div>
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
