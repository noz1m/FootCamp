import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { Check, ImagePlus, Plus, Star, Trash2, X } from 'lucide-react';
import { bookingsApi, clubsApi, stadiumsApi, type GetStadiumDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { formatDateTime, formatMoney, formatPercent } from '@/shared/lib/format';
import { amenityTypes, bookingStatus, labelOf, weekdays, workstationTypes } from '@/shared/lib/labels';
import { safeMediaUrl } from '@/shared/lib/url';
import {
  Badge,
  Button,
  Card,
  CardBody,
  CardHeader,
  Checkbox,
  Container,
  EmptyState,
  ErrorState,
  Field,
  Input,
  PageHeader,
  PageLoader,
  Pagination,
  Select,
  Spinner,
  Stat,
  StatusBadge,
  Tabs,
  Textarea,
  useToast,
} from '@/shared/ui';
import { ReviewSection } from '@/features/shared/ReviewSection';
import { tr } from '@/shared/i18n/tr';
import { venueCover } from '@/shared/lib/photos';

type Tab = 'general' | 'photos' | 'schedule' | 'amenities' | 'blocked' | 'bookings' | 'stats' | 'workstations' | 'games' | 'reviews';

export function OwnerVenueManagePage() {
  const { id = '' } = useParams();
  const [tab, setTab] = useState<Tab>('general');

  const { data: venue, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.stadium(id),
    queryFn: () => stadiumsApi.get(id),
    enabled: Boolean(id),
  });

  if (isLoading) return <PageLoader />;
  if (error || !venue) {
    return (
      <Container className="py-12">
        <ErrorState error={error ?? new Error('Объект не найден')} onRetry={refetch} />
      </Container>
    );
  }

  const isClub = venue.venueType === 'computer_club';

  const tabItems: { value: Tab; label: string }[] = [
    { value: 'general', label: tr('Основное') },
    { value: 'photos', label: tr('Фото') },
    { value: 'schedule', label: tr('Расписание') },
    { value: 'amenities', label: tr('Услуги') },
    { value: 'blocked', label: tr('Блокировки') },
    { value: 'bookings', label: tr('Бронирования') },
    { value: 'stats', label: tr('Статистика') },
    ...(isClub
      ? ([
          { value: 'workstations', label: tr('ПК и схема') },
          { value: 'games', label: tr('Игры') },
        ] as { value: Tab; label: string }[])
      : []),
    { value: 'reviews', label: tr('Отзывы') },
  ];

  return (
    <Container className="pb-16">
      <PageHeader
        title={venue.name}
        eyebrow={tr('Управление объектом')}
        image={venueCover(venue).src}
        subtitle={`${venue.city}, ${venue.address}`}
        actions={
          <Link to={isClub ? `/clubs/${venue.id}` : `/stadiums/${venue.id}`} className="btn btn-ghost btn-sm">
            {tr('Открыть публичную страницу →')}
          </Link>
        }
      />

      <Tabs value={tab} onChange={setTab} items={tabItems} className="mb-6" />

      {tab === 'general' && <GeneralTab venue={venue} isClub={isClub} />}
      {tab === 'photos' && <PhotosTab stadiumId={venue.id} />}
      {tab === 'schedule' && <ScheduleTab stadiumId={venue.id} />}
      {tab === 'amenities' && <AmenitiesTab stadiumId={venue.id} />}
      {tab === 'blocked' && <BlockedTimesTab stadiumId={venue.id} isClub={isClub} />}
      {tab === 'bookings' && <OwnerBookingsTab stadiumId={venue.id} isClub={isClub} />}
      {tab === 'stats' && <OwnerStatsTab stadiumId={venue.id} />}
      {tab === 'workstations' && isClub && <WorkstationsTab clubId={venue.id} />}
      {tab === 'games' && isClub && <GamesTab clubId={venue.id} />}
      {tab === 'reviews' && <ReviewSection stadiumId={venue.id} ownerId={venue.ownerId} isClub={isClub} />}
    </Container>
  );
}

function GeneralTab({ venue, isClub }: { venue: GetStadiumDTOs; isClub: boolean }) {
  const [name, setName] = useState(venue.name);
  const [description, setDescription] = useState(venue.description);
  const [address, setAddress] = useState(venue.address);
  const [city, setCity] = useState(venue.city);
  const [pricePerHour, setPricePerHour] = useState(String(venue.pricePerHour));
  const [fullVenuePricePerHour, setFullVenuePricePerHour] = useState(
    venue.fullVenuePricePerHour ? String(venue.fullVenuePricePerHour) : '',
  );
  const [discountPercentage, setDiscountPercentage] = useState(String(venue.discountPercentage));
  const [freeCancellationHours, setFreeCancellationHours] = useState(String(venue.freeCancellationHours));
  const [refundPercentage, setRefundPercentage] = useState(String(venue.refundPercentage));
  const [totalPCs, setTotalPCs] = useState('20');
  const [vipZoneAvailable, setVipZoneAvailable] = useState(false);
  const [consoleZoneAvailable, setConsoleZoneAvailable] = useState(false);
  const toast = useToast();
  const queryClient = useQueryClient();

  const clubQuery = useQuery({
    queryKey: queryKeys.club(venue.id),
    queryFn: () => clubsApi.get(venue.id),
    enabled: isClub,
  });

  useEffect(() => {
    if (!clubQuery.data) return;
    setTotalPCs(String(clubQuery.data.totalPCs));
    setVipZoneAvailable(clubQuery.data.vipZoneAvailable);
    setConsoleZoneAvailable(clubQuery.data.consoleZoneAvailable);
    setFullVenuePricePerHour(clubQuery.data.fullVenuePricePerHour ? String(clubQuery.data.fullVenuePricePerHour) : '');
  }, [clubQuery.data]);

  const save = useMutation({
    mutationFn: async (): Promise<unknown> =>
      isClub
        ? clubsApi.update(venue.id, {
            name: name.trim(),
            description: description.trim(),
            address: address.trim(),
            city: city.trim(),
            pricePerHour: Number(pricePerHour),
            fullVenuePricePerHour: fullVenuePricePerHour ? Number(fullVenuePricePerHour) : null,
            totalPCs: Number(totalPCs),
            vipZoneAvailable,
            consoleZoneAvailable,
            discountPercentage: Number(discountPercentage),
            freeCancellationHours: Number(freeCancellationHours),
            refundPercentage: Number(refundPercentage),
          })
        : stadiumsApi.update(venue.id, {
            name: name.trim(),
            description: description.trim(),
            address: address.trim(),
            city: city.trim(),
            pricePerHour: Number(pricePerHour),
            discountPercentage: Number(discountPercentage),
            freeCancellationHours: Number(freeCancellationHours),
            refundPercentage: Number(refundPercentage),
          }),
    onSuccess: () => {
      toast.success(tr('Изменения сохранены'));
      queryClient.invalidateQueries({ queryKey: queryKeys.stadium(venue.id) });
      queryClient.invalidateQueries({ queryKey: queryKeys.club(venue.id) });
      queryClient.invalidateQueries({ queryKey: queryKeys.myStadiums });
    },
  });

  return (
    <Card className="max-w-3xl">
      <CardHeader title={tr('Основные настройки, цены и правила отмены')} />
      <CardBody>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            save.mutate();
          }}
          className="space-y-4"
        >
          <Field label={tr('Название')} required>
            <Input required value={name} onChange={(e) => setName(e.target.value)} />
          </Field>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={tr('Город')} required>
              <Input required value={city} onChange={(e) => setCity(e.target.value)} />
            </Field>
            <Field label={tr('Адрес')} required>
              <Input required value={address} onChange={(e) => setAddress(e.target.value)} />
            </Field>
          </div>
          <Field label={tr('Описание')}>
            <Textarea value={description} onChange={(e) => setDescription(e.target.value)} />
          </Field>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Field label={tr('Цена / час (сум)')}>
              <Input type="number" min={0} value={pricePerHour} onChange={(e) => setPricePerHour(e.target.value)} />
            </Field>
            <Field label={tr('Скидка (%)')}>
              <Input type="number" min={0} max={90} value={discountPercentage} onChange={(e) => setDiscountPercentage(e.target.value)} />
            </Field>
            <Field label={tr('Беспл. отмена (ч)')}>
              <Input type="number" min={0} value={freeCancellationHours} onChange={(e) => setFreeCancellationHours(e.target.value)} />
            </Field>
            <Field label={tr('Возврат (%)')}>
              <Input type="number" min={0} max={100} value={refundPercentage} onChange={(e) => setRefundPercentage(e.target.value)} />
            </Field>
          </div>
          {isClub && (
            <div className="space-y-4 rounded-xl border border-ink-100 bg-ink-50 p-4">
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label={tr('Аренда всего зала / час (сум)')}>
                  <Input type="number" min={0} value={fullVenuePricePerHour} onChange={(e) => setFullVenuePricePerHour(e.target.value)} />
                </Field>
                <Field label={tr('Общее количество ПК')}>
                  <Input type="number" min={1} value={totalPCs} onChange={(e) => setTotalPCs(e.target.value)} />
                </Field>
              </div>
              <div className="flex flex-wrap gap-6">
                <Checkbox label={tr('Есть VIP-зона')} checked={vipZoneAvailable} onChange={(e) => setVipZoneAvailable(e.target.checked)} />
                <Checkbox label={tr('Есть консольная зона')} checked={consoleZoneAvailable} onChange={(e) => setConsoleZoneAvailable(e.target.checked)} />
              </div>
            </div>
          )}
          <div className="flex justify-end">
            <Button type="submit" loading={save.isPending}>
              {tr('Сохранить')}
            </Button>
          </div>
        </form>
      </CardBody>
    </Card>
  );
}

function PhotosTab({ stadiumId }: { stadiumId: string }) {
  const toast = useToast();
  const queryClient = useQueryClient();

  const { data: photos = [], isLoading } = useQuery({
    queryKey: ['owner', 'photos', stadiumId],
    queryFn: () => stadiumsApi.photos(stadiumId),
  });

  const upload = useMutation({
    mutationFn: (files: File[]) => stadiumsApi.uploadPhotos(stadiumId, files),
    onSuccess: () => {
      toast.success(tr('Фотографии загружены'));
      queryClient.invalidateQueries({ queryKey: ['owner', 'photos', stadiumId] });
      queryClient.invalidateQueries({ queryKey: queryKeys.stadium(stadiumId) });
    },
  });

  const setPrimary = useMutation({
    mutationFn: (photoId: string) => stadiumsApi.setPrimaryPhoto(stadiumId, photoId),
    onSuccess: () => {
      toast.success(tr('Главное фото обновлено'));
      queryClient.invalidateQueries({ queryKey: ['owner', 'photos', stadiumId] });
    },
  });

  const remove = useMutation({
    mutationFn: (photoId: string) => stadiumsApi.removePhoto(stadiumId, photoId),
    onSuccess: () => {
      toast.success(tr('Фото удалено'));
      queryClient.invalidateQueries({ queryKey: ['owner', 'photos', stadiumId] });
    },
  });

  return (
    <Card>
      <CardHeader
        title={tr('Фотографии (до 10 шт)')}
        action={
          <label className="btn btn-primary btn-sm cursor-pointer">
            <ImagePlus className="size-4" />
            {upload.isPending ? tr('Загрузка…') : tr('Загрузить фото')}
            <input
              type="file"
              accept="image/*"
              multiple
              className="hidden"
              disabled={upload.isPending}
              onChange={(e) => {
                const list = Array.from(e.target.files ?? []);
                if (list.length > 0) upload.mutate(list);
              }}
            />
          </label>
        }
      />
      <CardBody>
        {isLoading ? (
          <Spinner />
        ) : photos.length === 0 ? (
          <EmptyState title={tr('Фотографий нет')} />
        ) : (
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {photos.map((p) => {
              const src = safeMediaUrl(p.photoUrl);
              return (
                <div key={p.id} className="overflow-hidden rounded-xl border border-ink-100">
                  <div className="aspect-[16/10] bg-ink-100">
                    {src && <img src={src} alt="" className="h-full w-full object-cover" />}
                  </div>
                  <div className="flex items-center justify-between p-2">
                    {p.isPrimary ? (
                      <Badge tone="success">{tr('Главное')}</Badge>
                    ) : (
                      <Button size="sm" variant="ghost" icon={<Star className="size-3.5" />} onClick={() => setPrimary.mutate(p.id)}>
                        {tr('Сделать главным')}
                      </Button>
                    )}
                    <Button size="sm" variant="ghost" aria-label={tr('Удалить')} onClick={() => remove.mutate(p.id)}>
                      <Trash2 className="size-4 text-red-600" />
                    </Button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </CardBody>
    </Card>
  );
}

function ScheduleTab({ stadiumId }: { stadiumId: string }) {
  const toast = useToast();
  const queryClient = useQueryClient();
  const { data: schedules } = useQuery({
    queryKey: ['owner', 'schedules', stadiumId],
    queryFn: () => stadiumsApi.schedules(stadiumId),
  });

  const [rows, setRows] = useState(() =>
    weekdays.map((_, day) => ({ dayOfWeek: day, enabled: true, openTime: '09:00', closeTime: '23:00' })),
  );

  useEffect(() => {
    if (!schedules || schedules.length === 0) return;
    setRows(
      weekdays.map((_, day) => {
        const found = schedules.find((s) => s.dayOfWeek === day);
        return found
          ? { dayOfWeek: day, enabled: true, openTime: found.openTime.slice(0, 5), closeTime: found.closeTime.slice(0, 5) }
          : { dayOfWeek: day, enabled: false, openTime: '09:00', closeTime: '23:00' };
      }),
    );
  }, [schedules]);

  const save = useMutation({
    mutationFn: () =>
      stadiumsApi.setSchedules(
        stadiumId,
        rows
          .filter((r) => r.enabled)
          .map((r) => ({ dayOfWeek: r.dayOfWeek, openTime: `${r.openTime}:00`, closeTime: `${r.closeTime}:00` })),
      ),
    onSuccess: () => {
      toast.success(tr('Расписание сохранено'));
      queryClient.invalidateQueries({ queryKey: queryKeys.stadium(stadiumId) });
    },
  });

  return (
    <Card className="max-w-2xl">
      <CardHeader title={tr('Расписание работы по дням недели')} />
      <CardBody className="space-y-3">
        {rows.map((r, i) => (
          <div key={r.dayOfWeek} className="flex flex-wrap items-center gap-3 rounded-lg border border-ink-100 p-3">
            <div className="w-36">
              <Checkbox
                label={weekdays[r.dayOfWeek] ?? ''}
                checked={r.enabled}
                onChange={(e) => setRows((prev) => prev.map((x, idx) => (idx === i ? { ...x, enabled: e.target.checked } : x)))}
              />
            </div>
            <Input
              type="time"
              className="w-32"
              disabled={!r.enabled}
              value={r.openTime}
              onChange={(e) => setRows((prev) => prev.map((x, idx) => (idx === i ? { ...x, openTime: e.target.value } : x)))}
            />
            <span className="text-ink-400">—</span>
            <Input
              type="time"
              className="w-32"
              disabled={!r.enabled}
              value={r.closeTime}
              onChange={(e) => setRows((prev) => prev.map((x, idx) => (idx === i ? { ...x, closeTime: e.target.value } : x)))}
            />
          </div>
        ))}
        <div className="flex justify-end pt-2">
          <Button loading={save.isPending} onClick={() => save.mutate()}>
            {tr('Сохранить расписание')}
          </Button>
        </div>
      </CardBody>
    </Card>
  );
}

function AmenitiesTab({ stadiumId }: { stadiumId: string }) {
  const [amenityType, setAmenityType] = useState('parking');
  const [description, setDescription] = useState('');
  const [additionalPrice, setAdditionalPrice] = useState('0');
  const toast = useToast();
  const queryClient = useQueryClient();

  const { data: items = [] } = useQuery({
    queryKey: ['owner', 'amenities', stadiumId],
    queryFn: () => stadiumsApi.amenities(stadiumId),
  });

  const add = useMutation({
    mutationFn: () =>
      stadiumsApi.addAmenity(stadiumId, {
        amenityType,
        description: description.trim() || null,
        additionalPrice: Number(additionalPrice),
      }),
    onSuccess: () => {
      toast.success(tr('Услуга добавлена'));
      setDescription('');
      setAdditionalPrice('0');
      queryClient.invalidateQueries({ queryKey: ['owner', 'amenities', stadiumId] });
    },
  });

  const remove = useMutation({
    mutationFn: (amenityId: string) => stadiumsApi.removeAmenity(stadiumId, amenityId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['owner', 'amenities', stadiumId] });
    },
  });

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Card>
        <CardHeader title={tr('Добавить услугу')} />
        <CardBody className="space-y-4">
          <Field label={tr('Тип услуги')}>
            <Select value={amenityType} onChange={(e) => setAmenityType(e.target.value)}>
              {Object.entries(amenityTypes).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
          </Field>
          <Field label={tr('Описание')}>
            <Input value={description} onChange={(e) => setDescription(e.target.value)} placeholder={tr('Например: мячи и манишки')} />
          </Field>
          <Field label={tr('Доплата (сум)')}>
            <Input type="number" min={0} value={additionalPrice} onChange={(e) => setAdditionalPrice(e.target.value)} />
          </Field>
          <Button icon={<Plus className="size-4" />} loading={add.isPending} onClick={() => add.mutate()}>
            {tr('Добавить')}
          </Button>
        </CardBody>
      </Card>

      <Card>
        <CardHeader title={tr('Текущие услуги')} />
        <CardBody className="divide-y divide-ink-100">
          {items.length === 0 ? (
            <EmptyState title={tr('Услуги не добавлены')} />
          ) : (
            items.map((a) => (
              <div key={a.id} className="flex items-center justify-between py-3 first:pt-0 last:pb-0">
                <div>
                  <p className="text-sm font-medium text-ink-900">{amenityTypes[a.amenityType] ?? a.amenityType}</p>
                  <p className="text-xs text-ink-500">
                    {a.description || '—'} • {a.additionalPrice > 0 ? `+${formatMoney(a.additionalPrice)}` : tr('Бесплатно')}
                  </p>
                </div>
                <Button size="sm" variant="ghost" onClick={() => remove.mutate(a.id)}>
                  <Trash2 className="size-4 text-red-600" />
                </Button>
              </div>
            ))
          )}
        </CardBody>
      </Card>
    </div>
  );
}

function BlockedTimesTab({ stadiumId, isClub }: { stadiumId: string; isClub: boolean }) {
  const [workstationId, setWorkstationId] = useState('');
  const [startTime, setStartTime] = useState('');
  const [endTime, setEndTime] = useState('');
  const [reason, setReason] = useState('');
  const toast = useToast();
  const queryClient = useQueryClient();

  const { data: items = [] } = useQuery({
    queryKey: queryKeys.blockedTimes(stadiumId),
    queryFn: () => stadiumsApi.blockedTimes(stadiumId),
  });

  const { data: pcs = [] } = useQuery({
    queryKey: queryKeys.workstations(stadiumId),
    queryFn: () => clubsApi.workstations(stadiumId),
    enabled: isClub,
  });

  const add = useMutation({
    mutationFn: () =>
      stadiumsApi.addBlockedTime(stadiumId, {
        workstationId: workstationId || null,
        startTime: new Date(startTime).toISOString(),
        endTime: new Date(endTime).toISOString(),
        reason: reason.trim() || null,
      }),
    onSuccess: () => {
      toast.success(tr('Время заблокировано'));
      setReason('');
      queryClient.invalidateQueries({ queryKey: queryKeys.blockedTimes(stadiumId) });
    },
  });

  const remove = useMutation({
    mutationFn: (id: string) => stadiumsApi.removeBlockedTime(stadiumId, id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.blockedTimes(stadiumId) }),
  });

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Card>
        <CardHeader title={tr('Заблокировать время')} subtitle={tr('Техобслуживание, ремонт или личные нужды')} />
        <CardBody className="space-y-4">
          {isClub && pcs.length > 0 && (
            <Field label={tr('Рабочее место (опционально)')}>
              <Select value={workstationId} onChange={(e) => setWorkstationId(e.target.value)}>
                <option value="">{tr('Весь клуб целиком')}</option>
                {pcs.map((pc) => (
                  <option key={pc.id} value={pc.id}>
                    {tr('ПК #')}{pc.workstationNumber} ({workstationTypes[pc.workstationType] ?? pc.workstationType})
                  </option>
                ))}
              </Select>
            </Field>
          )}
          <Field label={tr('Начало')} required>
            <Input type="datetime-local" value={startTime} onChange={(e) => setStartTime(e.target.value)} />
          </Field>
          <Field label={tr('Конец')} required>
            <Input type="datetime-local" value={endTime} onChange={(e) => setEndTime(e.target.value)} />
          </Field>
          <Field label={tr('Причина')}>
            <Input value={reason} onChange={(e) => setReason(e.target.value)} placeholder={tr('Профилактика покрытия / ремонт')} />
          </Field>
          <Button disabled={!startTime || !endTime} loading={add.isPending} onClick={() => add.mutate()}>
            {tr('Заблокировать')}
          </Button>
        </CardBody>
      </Card>

      <Card>
        <CardHeader title={tr('Активные блокировки')} />
        <CardBody className="divide-y divide-ink-100">
          {items.length === 0 ? (
            <EmptyState title={tr('Блокировок нет')} />
          ) : (
            items.map((b) => (
              <div key={b.id} className="flex items-center justify-between py-3 first:pt-0 last:pb-0">
                <div>
                  <p className="text-sm font-medium text-ink-900">
                    {formatDateTime(b.startTime)} — {formatDateTime(b.endTime)}
                  </p>
                  {b.reason && <p className="text-xs text-ink-500">{b.reason}</p>}
                </div>
                <Button size="sm" variant="ghost" onClick={() => remove.mutate(b.id)}>
                  <Trash2 className="size-4 text-red-600" />
                </Button>
              </div>
            ))
          )}
        </CardBody>
      </Card>
    </div>
  );
}

function OwnerBookingsTab({ stadiumId, isClub }: { stadiumId: string; isClub: boolean }) {
  const [statusFilter, setStatusFilter] = useState('');
  const [workstationId, setWorkstationId] = useState('');
  const [page, setPage] = useState(1);
  const queryClient = useQueryClient();
  const toast = useToast();

  const { data: pcs = [] } = useQuery({
    queryKey: queryKeys.workstations(stadiumId),
    queryFn: () => clubsApi.workstations(stadiumId),
    enabled: isClub,
  });

  const filter = {
    pageNumber: page,
    pageSize: 15,
    status: statusFilter || undefined,
    workstationId: workstationId || undefined,
  };

  const { data, isLoading } = useQuery({
    queryKey: queryKeys.ownerBookings(stadiumId, filter),
    queryFn: () => bookingsApi.forStadium(stadiumId, filter),
  });

  const confirmBooking = useMutation({
    mutationFn: (id: string) => bookingsApi.confirm(id),
    onSuccess: () => {
      toast.success(tr('Бронирование подтверждено'));
      queryClient.invalidateQueries({ queryKey: ['owner', 'bookings', stadiumId] });
    },
  });

  const cancelBooking = useMutation({
    mutationFn: (id: string) => bookingsApi.cancel(id, tr('Отменено владельцем')),
    onSuccess: () => {
      toast.info(tr('Бронирование отменено'));
      queryClient.invalidateQueries({ queryKey: ['owner', 'bookings', stadiumId] });
    },
  });

  return (
    <Card>
      <CardHeader
        title={tr('Бронирования объекта')}
        action={
          <div className="flex flex-wrap gap-2">
            {isClub && pcs.length > 0 && (
              <Select className="w-36" value={workstationId} onChange={(e) => { setWorkstationId(e.target.value); setPage(1); }}>
                <option value="">{tr('Все ПК')}</option>
                {pcs.map((pc) => (
                  <option key={pc.id} value={pc.id}>
                    {tr('ПК #')}{pc.workstationNumber}
                  </option>
                ))}
              </Select>
            )}
            <Select className="w-44" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
              <option value="">{tr('Все статусы')}</option>
              <option value="pending">{tr('Ожидает оплаты')}</option>
              <option value="confirmed">{tr('Оплачено')}</option>
              <option value="completed">{tr('Завершено')}</option>
              <option value="cancelled">{tr('Отменено')}</option>
            </Select>
          </div>
        }
      />
      <CardBody>
        {isLoading ? (
          <Spinner />
        ) : !data || data.items.length === 0 ? (
          <EmptyState title={tr('Бронирований пока нет')} />
        ) : (
          <div className="space-y-4">
            <div className="divide-y divide-ink-100">
              {data.items.map((b) => (
                <div key={b.id} className="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0">
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="font-medium text-ink-900">{b.userFullName}</span>
                      <StatusBadge label={labelOf(bookingStatus, b.status)} />
                    </div>
                    <p className="text-xs text-ink-500">
                      {formatDateTime(b.startTime)} — {formatDateTime(b.endTime)} • {formatMoney(b.totalPrice)}
                      {b.workstationNumbers.length > 0 && tr(' • ПК: {0}', b.workstationNumbers.map((n) => `#${n}`).join(', '))}
                    </p>
                  </div>
                  <div className="flex gap-2">
                    {b.status === 'pending' && (
                      <Button size="sm" icon={<Check className="size-4" />} onClick={() => confirmBooking.mutate(b.id)}>
                        {tr('Подтвердить')}
                      </Button>
                    )}
                    {(b.status === 'pending' || b.status === 'confirmed') && (
                      <Button size="sm" variant="outline" icon={<X className="size-4" />} onClick={() => cancelBooking.mutate(b.id)}>
                        {tr('Отменить')}
                      </Button>
                    )}
                  </div>
                </div>
              ))}
            </div>
            <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
          </div>
        )}
      </CardBody>
    </Card>
  );
}

function OwnerStatsTab({ stadiumId }: { stadiumId: string }) {
  const [periodMode, setPeriodMode] = useState<'day' | 'month'>('day');
  const { data: stats, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.ownerStats(stadiumId),
    queryFn: () => stadiumsApi.statistics(stadiumId),
  });

  if (isLoading) return <Spinner />;
  if (error || !stats) return <ErrorState error={error ?? new Error('Нет данных')} onRetry={refetch} />;

  const revenueSeries = periodMode === 'day' ? stats.revenueByDay : stats.revenueByMonth;

  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Stat label={tr('Общий доход')} value={formatMoney(stats.totalRevenue)} />
        <Stat label={tr('Всего бронирований')} value={stats.totalBookings} hint={tr('Завершено: {0}, отмен: {1}', stats.completedBookings, stats.cancelledBookings)} />
        <Stat label={tr('Загруженность')} value={formatPercent(stats.occupancyRate)} hint={tr('Забронировано {0} ч.', stats.bookedHours)} />
        <Stat label={tr('Средний рейтинг')} value={stats.averageRating.toFixed(1)} hint={tr('Отзывов: {0}', stats.totalReviews)} />
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <Card>
          <CardHeader
            title={periodMode === 'day' ? tr('Доход по дням') : tr('Доход по месяцам')}
            action={
              <div className="flex gap-1">
                <Button size="sm" variant={periodMode === 'day' ? 'primary' : 'outline'} onClick={() => setPeriodMode('day')}>
                  {tr('Дни')}
                </Button>
                <Button size="sm" variant={periodMode === 'month' ? 'primary' : 'outline'} onClick={() => setPeriodMode('month')}>
                  {tr('Месяцы')}
                </Button>
              </div>
            }
          />
          <CardBody className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={revenueSeries}>
                <CartesianGrid strokeDasharray="3 3" stroke="var(--rule-soft)" />
                <XAxis dataKey="period" tick={{ fontSize: 11 }} />
                <YAxis tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', border: '1px solid var(--rule)', color: 'var(--ink)' }} cursor={{ fill: 'var(--surface-2)' }} />
                <Bar dataKey="revenue" fill="var(--primary)" radius={0} name={tr('Доход (сум)')} />
              </BarChart>
            </ResponsiveContainer>
          </CardBody>
        </Card>

        <Card>
          <CardHeader title={tr('Загруженность по часам')} />
          <CardBody className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={stats.loadByHour}>
                <CartesianGrid strokeDasharray="3 3" stroke="var(--rule-soft)" />
                <XAxis dataKey="hour" tick={{ fontSize: 11 }} />
                <YAxis tick={{ fontSize: 11 }} />
                <Tooltip contentStyle={{ background: 'var(--surface)', border: '1px solid var(--rule)', color: 'var(--ink)' }} cursor={{ fill: 'var(--surface-2)' }} />
                <Bar dataKey="bookings" fill="var(--accent-ink)" radius={0} name={tr('Бронирований')} />
              </BarChart>
            </ResponsiveContainer>
          </CardBody>
        </Card>
      </div>

      {stats.revenueByWorkstationType.length > 0 && (
        <Card>
          <CardHeader title={tr('Доход по типам мест (Standard / VIP / Console)')} />
          <CardBody className="grid gap-3 sm:grid-cols-3">
            {stats.revenueByWorkstationType.map((r) => (
              <Stat key={r.workstationType} label={workstationTypes[r.workstationType] ?? r.workstationType} value={formatMoney(r.revenue)} />
            ))}
          </CardBody>
        </Card>
      )}

      {stats.workstations.length > 0 && (
        <Card>
          <CardHeader title={tr('Статистика по каждому ПК')} />
          <CardBody className="p-0">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-ink-100 bg-ink-50 text-xs uppercase text-ink-500">
                  <tr>
                    <th className="px-4 py-2.5">{tr('ПК')}</th>
                    <th className="px-4 py-2.5">{tr('Тип')}</th>
                    <th className="px-4 py-2.5">{tr('Броней')}</th>
                    <th className="px-4 py-2.5">{tr('Часов')}</th>
                    <th className="px-4 py-2.5">{tr('Доход')}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-ink-100">
                  {stats.workstations.map((w) => (
                    <tr key={w.workstationId}>
                      <td className="px-4 py-2.5 font-medium text-ink-900">#{w.workstationNumber}</td>
                      <td className="px-4 py-2.5">{workstationTypes[w.workstationType] ?? w.workstationType}</td>
                      <td className="px-4 py-2.5">{w.bookings}</td>
                      <td className="px-4 py-2.5">{w.bookedHours} {tr('ч.')}</td>
                      <td className="px-4 py-2.5 font-medium text-brand-700">{formatMoney(w.revenue)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </CardBody>
        </Card>
      )}
    </div>
  );
}

function WorkstationsTab({ clubId }: { clubId: string }) {
  const [workstationNumber, setWorkstationNumber] = useState('1');
  const [workstationType, setWorkstationType] = useState('standard');
  const [cpu, setCpu] = useState('');
  const [gpu, setGpu] = useState('');
  const [ramGb, setRamGb] = useState('32');
  const [monitorSize, setMonitorSize] = useState('27');
  const [monitorHz, setMonitorHz] = useState('240');
  const [peripherals, setPeripherals] = useState('');
  const [pricePerHour, setPricePerHour] = useState('25000');
  const [positionX, setPositionX] = useState('0');
  const [positionY, setPositionY] = useState('0');
  const toast = useToast();
  const queryClient = useQueryClient();

  const { data: pcs = [] } = useQuery({
    queryKey: queryKeys.workstations(clubId),
    queryFn: () => clubsApi.workstations(clubId),
  });

  const add = useMutation({
    mutationFn: () =>
      clubsApi.addWorkstation(clubId, {
        workstationNumber: Number(workstationNumber),
        workstationType,
        cpu: cpu.trim() || null,
        gpu: gpu.trim() || null,
        ramGb: ramGb ? Number(ramGb) : null,
        monitorSize: monitorSize ? Number(monitorSize) : null,
        monitorHz: monitorHz ? Number(monitorHz) : null,
        peripherals: peripherals.trim() || null,
        pricePerHour: Number(pricePerHour),
        isAvailable: true,
        positionX: Number(positionX),
        positionY: Number(positionY),
      }),
    onSuccess: () => {
      toast.success(tr('Рабочее место добавлено'));
      setWorkstationNumber(String(Number(workstationNumber) + 1));
      setPositionX(String((Number(positionX) + 1) % 6));
      queryClient.invalidateQueries({ queryKey: queryKeys.workstations(clubId) });
    },
  });

  const toggleAvailable = useMutation({
    mutationFn: ({ pcId, isAvailable }: { pcId: string; isAvailable: boolean }) =>
      clubsApi.updateWorkstation(clubId, pcId, { isAvailable }),
    onSuccess: () => {
      toast.success(tr('Доступность ПК обновлена'));
      queryClient.invalidateQueries({ queryKey: queryKeys.workstations(clubId) });
    },
  });

  const remove = useMutation({
    mutationFn: (pcId: string) => clubsApi.removeWorkstation(clubId, pcId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.workstations(clubId) }),
  });

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Card>
        <CardHeader title={tr('Добавить ПК / консоль')} />
        <CardBody className="space-y-3">
          <div className="grid grid-cols-3 gap-3">
            <Field label={tr('Номер')}>
              <Input type="number" min={1} value={workstationNumber} onChange={(e) => setWorkstationNumber(e.target.value)} />
            </Field>
            <Field label={tr('Тип')}>
              <Select value={workstationType} onChange={(e) => setWorkstationType(e.target.value)}>
                {Object.entries(workstationTypes).map(([k, v]) => (
                  <option key={k} value={k}>
                    {v}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label={tr('Цена / ч')}>
              <Input type="number" min={0} value={pricePerHour} onChange={(e) => setPricePerHour(e.target.value)} />
            </Field>
          </div>
          <div className="grid grid-cols-2 gap-3">
            <Field label="CPU">
              <Input placeholder="Intel i7-14700K" value={cpu} onChange={(e) => setCpu(e.target.value)} />
            </Field>
            <Field label="GPU">
              <Input placeholder="RTX 4070 Ti" value={gpu} onChange={(e) => setGpu(e.target.value)} />
            </Field>
          </div>
          <div className="grid grid-cols-3 gap-3">
            <Field label={tr('RAM (ГБ)')}>
              <Input type="number" value={ramGb} onChange={(e) => setRamGb(e.target.value)} />
            </Field>
            <Field label={tr('Монитор (")')}>
              <Input type="number" value={monitorSize} onChange={(e) => setMonitorSize(e.target.value)} />
            </Field>
            <Field label={tr('Гц')}>
              <Input type="number" value={monitorHz} onChange={(e) => setMonitorHz(e.target.value)} />
            </Field>
          </div>
          <Field label={tr('Периферия')}>
            <Input placeholder="Logitech G Pro X, HyperX Cloud" value={peripherals} onChange={(e) => setPeripherals(e.target.value)} />
          </Field>
          <div className="grid grid-cols-2 gap-3">
            <Field label={tr('Позиция X на схеме')}>
              <Input type="number" min={0} value={positionX} onChange={(e) => setPositionX(e.target.value)} />
            </Field>
            <Field label={tr('Позиция Y на схеме')}>
              <Input type="number" min={0} value={positionY} onChange={(e) => setPositionY(e.target.value)} />
            </Field>
          </div>
          <Button icon={<Plus className="size-4" />} loading={add.isPending} onClick={() => add.mutate()}>
            {tr('Добавить место')}
          </Button>
        </CardBody>
      </Card>

      <Card>
        <CardHeader title={tr('Рабочие места ({0})', pcs.length)} />
        <CardBody className="divide-y divide-ink-100">
          {pcs.length === 0 ? (
            <EmptyState title={tr('ПК ещё не добавлены')} />
          ) : (
            pcs.map((pc) => (
              <div key={pc.id} className="flex items-center justify-between py-2.5 first:pt-0 last:pb-0 text-sm">
                <div>
                  <p className="font-medium text-ink-900">
                    {tr('ПК #')}{pc.workstationNumber} ({workstationTypes[pc.workstationType] ?? pc.workstationType}) — {formatMoney(pc.pricePerHour)}{tr('/ч')}
                  </p>
                  <p className="text-xs text-ink-500">
                    {[pc.cpu, pc.gpu, pc.ramGb ? `${pc.ramGb}GB` : null].filter(Boolean).join(' • ') || tr('Без описания')}
                  </p>
                </div>
                <div className="flex items-center gap-2">
                  <Button
                    size="sm"
                    variant="outline"
                    onClick={() => toggleAvailable.mutate({ pcId: pc.id, isAvailable: !pc.isAvailable })}
                  >
                    {pc.isAvailable ? tr('Отключить') : tr('Включить')}
                  </Button>
                  <Button size="sm" variant="ghost" onClick={() => remove.mutate(pc.id)}>
                    <Trash2 className="size-4 text-red-600" />
                  </Button>
                </div>
              </div>
            ))
          )}
        </CardBody>
      </Card>
    </div>
  );
}

function GamesTab({ clubId }: { clubId: string }) {
  const [gameName, setGameName] = useState('');
  const [isInstalled, setIsInstalled] = useState(true);
  const toast = useToast();
  const queryClient = useQueryClient();

  const { data: games = [] } = useQuery({
    queryKey: queryKeys.games(clubId),
    queryFn: () => clubsApi.games(clubId),
  });

  const add = useMutation({
    mutationFn: () => clubsApi.addGame(clubId, { gameName: gameName.trim(), isInstalled }),
    onSuccess: () => {
      toast.success(tr('Игра добавлена'));
      setGameName('');
      queryClient.invalidateQueries({ queryKey: queryKeys.games(clubId) });
    },
  });

  const toggleInstalled = useMutation({
    mutationFn: ({ gameId, gameName: name, isInstalled: installed }: { gameId: string; gameName: string; isInstalled: boolean }) =>
      clubsApi.updateGame(clubId, gameId, { gameName: name, isInstalled: installed }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.games(clubId) }),
  });

  const uploadIcon = useMutation({
    mutationFn: ({ gameId, file }: { gameId: string; file: File }) => clubsApi.uploadGameIcon(clubId, gameId, file),
    onSuccess: () => {
      toast.success(tr('Иконка игры загружена'));
      queryClient.invalidateQueries({ queryKey: queryKeys.games(clubId) });
    },
  });

  const remove = useMutation({
    mutationFn: (gameId: string) => clubsApi.removeGame(clubId, gameId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.games(clubId) }),
  });

  return (
    <div className="grid gap-6 lg:grid-cols-2">
      <Card>
        <CardHeader title={tr('Добавить игру')} />
        <CardBody className="space-y-4">
          <Field label={tr('Название игры')} required>
            <Input value={gameName} onChange={(e) => setGameName(e.target.value)} placeholder="CS2, Dota 2, Valorant..." />
          </Field>
          <Checkbox label={tr('Игра установлена на ПК')} checked={isInstalled} onChange={(e) => setIsInstalled(e.target.checked)} />
          <Button disabled={!gameName.trim()} loading={add.isPending} onClick={() => add.mutate()}>
            {tr('Добавить игру')}
          </Button>
        </CardBody>
      </Card>

      <Card>
        <CardHeader title={tr('Игры клуба ({0})', games.length)} />
        <CardBody className="divide-y divide-ink-100">
          {games.length === 0 ? (
            <EmptyState title={tr('Игры не добавлены')} />
          ) : (
            games.map((g) => {
              const iconUrl = safeMediaUrl(g.gameIcon);
              return (
                <div key={g.id} className="flex flex-wrap items-center justify-between gap-2 py-2.5 first:pt-0 last:pb-0">
                  <div className="flex items-center gap-2">
                    {iconUrl && <img src={iconUrl} alt="" className="size-6 rounded object-cover" />}
                    <span className="text-sm font-medium text-ink-900">{g.gameName}</span>
                    <button
                      type="button"
                      onClick={() => toggleInstalled.mutate({ gameId: g.id, gameName: g.gameName, isInstalled: !g.isInstalled })}
                    >
                      <Badge tone={g.isInstalled ? 'success' : 'neutral'}>{g.isInstalled ? tr('Установлена') : tr('Не установлена')}</Badge>
                    </button>
                  </div>
                  <div className="flex items-center gap-1">
                    <label className="inline-flex cursor-pointer items-center gap-1 rounded-lg border border-ink-200 px-2 py-1 text-xs text-ink-700 hover:bg-ink-50">
                      <ImagePlus className="size-3.5" />
                      {tr('Иконка')}
                      <input
                        type="file"
                        accept="image/*"
                        className="hidden"
                        onChange={(e) => {
                          const file = e.target.files?.[0];
                          if (file) uploadIcon.mutate({ gameId: g.id, file });
                        }}
                      />
                    </label>
                    <Button size="sm" variant="ghost" onClick={() => remove.mutate(g.id)}>
                      <Trash2 className="size-4 text-red-600" />
                    </Button>
                  </div>
                </div>
              );
            })
          )}
        </CardBody>
      </Card>
    </div>
  );
}
