import { useMemo, useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Cpu, Flag, Gamepad2, MapPin, Monitor, ShieldCheck } from 'lucide-react';
import { bookingsApi, clubsApi, type WorkstationAvailabilityDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { formatMoney, toLocalDateParam } from '@/shared/lib/format';
import { amenityTypes, weekdays, workstationTypes } from '@/shared/lib/labels';
import { safeMediaUrl } from '@/shared/lib/url';
import {
  Badge,
  Button,
  Card,
  CardBody,
  CardHeader,
  Checkbox,
  Container,
  ErrorState,
  Field,
  Input,
  PageLoader,
  Select,
  Spinner,
  useToast,
} from '@/shared/ui';
import { FavoriteButton } from '@/features/shared/FavoriteButton';
import { PhotoGallery } from '@/features/shared/PhotoGallery';
import { VenueHero } from '@/features/shared/VenueHero';
import { venueCover } from '@/shared/lib/photos';
import { ReportModal } from '@/features/shared/ReportModal';
import { ReviewSection } from '@/features/shared/ReviewSection';
import { VenueMap } from '@/features/shared/VenueMap';
import { tr } from '@/shared/i18n/tr';

export function ClubDetailPage() {
  const { id = '' } = useParams();
  const { status } = useAuth();
  const navigate = useNavigate();
  const toast = useToast();
  const queryClient = useQueryClient();

  const [bookingMode, setBookingMode] = useState<'specific_pcs' | 'full_venue'>('specific_pcs');
  const [date, setDate] = useState(() => toLocalDateParam(new Date()));
  const [time, setTime] = useState('18:00');
  const [hours, setHours] = useState(2);
  const [typeFilter, setTypeFilter] = useState('');
  const [selectedPcIds, setSelectedPcIds] = useState<string[]>([]);
  const [selectedAmenityIds, setSelectedAmenityIds] = useState<string[]>([]);
  const [reportOpen, setReportOpen] = useState(false);

  const { data: club, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.club(id),
    queryFn: () => clubsApi.get(id),
    enabled: Boolean(id),
  });

  useDocumentTitle(club?.name ?? tr('Компьютерный клуб'));

  const workstationsQuery = useQuery({
    queryKey: queryKeys.workstations(id),
    queryFn: () => clubsApi.workstations(id),
    enabled: Boolean(id),
  });

  const availabilityQuery = useQuery({
    queryKey: queryKeys.clubAvailability(id, date, time, hours, typeFilter || undefined),
    queryFn: () => clubsApi.availability(id, date, time, hours, typeFilter || undefined),
    enabled: Boolean(id && date && time),
  });

  const availability = useMemo(() => availabilityQuery.data ?? [], [availabilityQuery.data]);
  const allWorkstations = workstationsQuery.data ?? [];

  const togglePc = (pc: WorkstationAvailabilityDTOs) => {
    if (pc.status !== 'free') return;
    setSelectedPcIds((prev) => (prev.includes(pc.workstationId) ? prev.filter((x) => x !== pc.workstationId) : [...prev, pc.workstationId]));
  };

  const selectedPcs = useMemo(
    () => availability.filter((pc) => selectedPcIds.includes(pc.workstationId) && pc.status === 'free'),
    [availability, selectedPcIds],
  );

  const pcsPrice = useMemo(() => {
    if (bookingMode === 'full_venue') {
      const rate = club?.fullVenuePricePerHour ?? (club?.pricePerHour ?? 0) * Math.max(1, club?.totalPCs ?? 1);
      return rate * hours;
    }
    return selectedPcs.reduce((sum, pc) => sum + pc.pricePerHour * hours, 0);
  }, [bookingMode, club, hours, selectedPcs]);

  const amenitiesPrice = useMemo(
    () =>
      (club?.amenities ?? [])
        .filter((a) => selectedAmenityIds.includes(a.id))
        .reduce((sum, a) => sum + a.additionalPrice, 0),
    [club, selectedAmenityIds],
  );

  const totalPrice = pcsPrice + amenitiesPrice;

  const bookMutation = useMutation({
    mutationFn: () => {
      const start = new Date(`${date}T${time}:00`);
      const end = new Date(start.getTime() + hours * 3600_000);
      return bookingsApi.create({
        stadiumId: id,
        startTime: start.toISOString(),
        endTime: end.toISOString(),
        prepaymentAmount: totalPrice,
        bookingType: bookingMode,
        workstationIds: bookingMode === 'specific_pcs' ? selectedPcs.map((p) => p.workstationId) : [],
        amenityIds: selectedAmenityIds,
      });
    },
    onSuccess: () => {
      toast.success(tr('Бронирование создано! Перейдите к оплате в разделе «Мои бронирования».'));
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] });
      navigate('/me/bookings');
    },
  });

  if (isLoading) return <PageLoader />;
  if (error || !club) {
    return (
      <Container className="py-12">
        <ErrorState error={error ?? new Error('Клуб не найден')} onRetry={refetch} />
      </Container>
    );
  }

  const maxCol = Math.max(1, ...availability.map((p) => p.positionX + 1));

  return (
    <Container className="space-y-8 pt-6 pb-16">
      <VenueHero
        cover={venueCover({ ...club, venueType: 'computer_club' })}
        title={club.name}
        eyebrow={
          <>
            <span className="photo-chip">{tr('Киберспорт')}</span>
            {club.vipZoneAvailable && <span className="photo-chip">{tr('VIP-зона')}</span>}
            {club.consoleZoneAvailable && <span className="photo-chip">{tr('Консольная зона')}</span>}
          </>
        }
        facts={
          <>
            <span className="inline-flex items-center gap-1.5">
              <MapPin className="size-4" aria-hidden />
              {club.city}, {club.address}
            </span>
            <span className="mono inline-flex items-center gap-1.5">
              ★ {club.averageRating > 0 ? club.averageRating.toFixed(1) : '—'}
              <span className="font-sans opacity-75">· {tr('Отзывов: {0}', club.totalReviews)}</span>
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Monitor className="size-4" aria-hidden />
              {club.availablePCs} {tr('из')}{' '}{club.totalPCs} {tr('ПК доступны')}
            </span>
            <span className="price-tag">
              {tr('от')} {formatMoney(club.pricePerHour)}
              <span className="text-xs opacity-80">{tr('/ч')}</span>
            </span>
          </>
        }
        actions={
          <>
            <FavoriteButton stadiumId={club.id} />
            {status === 'authenticated' && (
              <Button variant="ghost" icon={<Flag className="size-4" />} onClick={() => setReportOpen(true)}>
                {tr('Пожаловаться')}
              </Button>
            )}
          </>
        }
      />

      <div className="grid gap-8 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          {club.photoUrls.length > 1 && <PhotoGallery photos={club.photoUrls} alt={club.name} />}

          <Card>
            <CardHeader title={tr('О клубе')} />
            <CardBody className="space-y-4">
              <p className="whitespace-pre-line text-sm text-ink-700">{club.description || tr('Описание не указано.')}</p>
              <div className="flex items-center gap-2 text-xs text-ink-500">
                <ShieldCheck className="size-4 text-accent-ink" />
                {tr('Бесплатная отмена за')}{' '}{club.freeCancellationHours} {tr('ч. (возврат')}{' '}{club.refundPercentage}%)
              </div>
            </CardBody>
          </Card>

          {club.games.length > 0 && (
            <Card>
              <CardHeader title={tr('Установленные игры')} subtitle={tr('Всего: {0}', club.games.length)} />
              <CardBody className="flex flex-wrap gap-2">
                {club.games.map((g) => {
                  const icon = safeMediaUrl(g.gameIcon);
                  return (
                    <div
                      key={g.id}
                      className={`inline-flex items-center gap-2 rounded-lg border px-3 py-1.5 text-sm ${
                        g.isInstalled ? 'border-ink-200 bg-white text-ink-900' : 'border-ink-100 bg-ink-50 text-ink-400'
                      }`}
                    >
                      {icon ? <img src={icon} alt="" className="size-5 rounded object-cover" /> : <Gamepad2 className="size-4 text-accent-ink" />}
                      <span>{g.gameName}</span>
                    </div>
                  );
                })}
              </CardBody>
            </Card>
          )}

          {/* Интерактивная схема зала с цветовой индикацией (ТЗ 3.11.2) */}
          <Card>
            <CardHeader
              title={tr('Схема зала и выбор ПК')}
              subtitle={tr('Нажмите на свободный ПК (зелёный), чтобы добавить его в бронь')}
              action={
                <Select
                  aria-label={tr('Фильтр по типу места')}
                  className="w-36"
                  value={typeFilter}
                  onChange={(e) => setTypeFilter(e.target.value)}
                >
                  <option value="">{tr('Все зоны')}</option>
                  {Object.entries(workstationTypes).map(([k, v]) => (
                    <option key={k} value={k}>
                      {v}
                    </option>
                  ))}
                </Select>
              }
            />
            <CardBody className="space-y-4">
              <div className="flex flex-wrap gap-4 text-xs text-ink-600">
                {/* DS 3.15: статус места передаётся формой и текстом, не только цветом */}
                <span className="inline-flex items-center gap-1.5">
                  <span className="seat !min-h-0 size-4 !p-0" aria-hidden /> {tr('Свободно')}
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <span className="seat !min-h-0 h-4 !px-1 !py-0 text-[10px]" data-state="busy" aria-hidden>00</span> {tr('Занято')}
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <span className="seat !min-h-0 size-4 !p-0" data-state="maintenance" aria-hidden /> {tr('Недоступно / ремонт')}
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <span className="seat !min-h-0 size-4 !p-0" data-state="selected" aria-hidden /> {tr('Выбрано вами')}
                </span>
              </div>

              {availabilityQuery.isLoading ? (
                <div className="flex justify-center py-8">
                  <Spinner />
                </div>
              ) : availability.length === 0 ? (
                <p className="text-sm text-ink-500">{tr('Рабочие места ещё не настроены.')}</p>
              ) : (
                <div
                  className="grid gap-2 overflow-x-auto rounded-xl bg-surface-2 p-4"
                  style={{ gridTemplateColumns: `repeat(${Math.min(maxCol, 10)}, minmax(68px, 1fr))` }}
                >
                  {availability.map((pc) => {
                    const isSelected = selectedPcIds.includes(pc.workstationId) && pc.status === 'free';
                    const isFree = pc.status === 'free';
                    return (
                      <button
                        key={pc.workstationId}
                        type="button"
                        disabled={!isFree || bookingMode === 'full_venue'}
                        onClick={() => togglePc(pc)}
                        className="seat text-center"
                        data-state={isSelected ? 'selected' : isFree ? 'free' : pc.status === 'unavailable' ? 'maintenance' : 'busy'}
                        aria-pressed={isFree ? isSelected : undefined}
                        aria-label={tr('ПК #{0}, {1}', pc.workstationNumber, isSelected ? 'выбрано' : isFree ? 'свободно' : pc.status === 'unavailable' ? 'недоступно' : 'занято')}
                      >
                        <Monitor className="size-4" />
                        <span className="mt-1 text-xs font-bold">#{pc.workstationNumber}</span>
                        <span className="text-[10px] uppercase opacity-75">{pc.workstationType}</span>
                      </button>
                    );
                  })}
                </div>
              )}
            </CardBody>
          </Card>

          {allWorkstations.length > 0 && (
            <Card>
              <CardHeader title={tr('Характеристики рабочих мест')} />
              <CardBody className="grid gap-3 sm:grid-cols-2">
                {allWorkstations.map((pc) => (
                  <div key={pc.id} className="rounded-xl border border-ink-100 p-3 text-sm">
                    <div className="flex items-center justify-between">
                      <span className="font-semibold text-ink-900">
                        {tr('ПК #')}{pc.workstationNumber} ({workstationTypes[pc.workstationType] ?? pc.workstationType})
                      </span>
                      <span className="font-semibold text-brand-700">{formatMoney(pc.pricePerHour)}{tr('/ч')}</span>
                    </div>
                    <div className="mt-2 space-y-1 text-xs text-ink-600">
                      {pc.cpu && (
                        <p className="flex items-center gap-1.5">
                          <Cpu className="size-3.5 text-ink-400" />
                          CPU: {pc.cpu}
                        </p>
                      )}
                      {pc.gpu && <p>GPU: {pc.gpu}</p>}
                      {(pc.ramGb || pc.monitorSize || pc.monitorHz) && (
                        <p>
                          {pc.ramGb ? tr('RAM {0} ГБ', pc.ramGb) : ''}
                          {pc.monitorSize ? ` • ${pc.monitorSize}"` : ''}
                          {pc.monitorHz ? tr(' {0} Гц', pc.monitorHz) : ''}
                        </p>
                      )}
                      {pc.peripherals && <p className="text-ink-500">{tr('Периферия:')}{' '}{pc.peripherals}</p>}
                    </div>
                  </div>
                ))}
              </CardBody>
            </Card>
          )}

          {club.schedules.length > 0 && (
            <Card>
              <CardHeader title={tr('Расписание работы')} />
              <CardBody className="grid gap-2 sm:grid-cols-2">
                {club.schedules
                  .slice()
                  .sort((a, b) => a.dayOfWeek - b.dayOfWeek)
                  .map((sch) => (
                    <div key={sch.id} className="flex justify-between rounded-lg bg-ink-50 px-3 py-2 text-sm">
                      <span className="font-medium text-ink-700">{weekdays[sch.dayOfWeek]}</span>
                      <span className="text-ink-600">
                        {sch.openTime.slice(0, 5)} – {sch.closeTime.slice(0, 5)}
                      </span>
                    </div>
                  ))}
              </CardBody>
            </Card>
          )}

          <VenueMap items={[{ ...club, venueType: 'computer_club' }]} height="h-72" />
          <ReviewSection stadiumId={club.id} ownerId={club.ownerId} isClub />
        </div>

        <div className="lg:sticky lg:top-24 lg:self-start">
          <Card>
            <CardHeader title={tr('Бронирование клуба')} />
            <CardBody className="space-y-4">
              <div className="grid grid-cols-2 gap-2">
                <button
                  type="button"
                  onClick={() => setBookingMode('specific_pcs')}
                  className={`rounded-lg border px-3 py-2 text-xs font-medium ${
                    bookingMode === 'specific_pcs' ? 'border-brand-600 bg-brand-50 text-brand-700' : 'border-ink-200 text-ink-600'
                  }`}
                >
                  {tr('Конкретные ПК')}
                </button>
                <button
                  type="button"
                  onClick={() => setBookingMode('full_venue')}
                  className={`rounded-lg border px-3 py-2 text-xs font-medium ${
                    bookingMode === 'full_venue' ? 'border-brand-600 bg-brand-50 text-brand-700' : 'border-ink-200 text-ink-600'
                  }`}
                >
                  {tr('Весь зал')}
                </button>
              </div>

              <div className="grid gap-3 sm:grid-cols-2">
                <Field label={tr('Дата')}>
                  <Input type="date" min={toLocalDateParam(new Date())} value={date} onChange={(e) => setDate(e.target.value)} />
                </Field>
                <Field label={tr('Начало')}>
                  <Input type="time" value={time} onChange={(e) => setTime(e.target.value)} />
                </Field>
              </div>

              <Field label={tr('Длительность (часов)')}>
                <Select value={String(hours)} onChange={(e) => setHours(Number(e.target.value))}>
                  {[1, 2, 3, 4, 5, 6, 8, 12].map((h) => (
                    <option key={h} value={h}>
                      {h} {tr('ч.')}
                    </option>
                  ))}
                </Select>
              </Field>

              {bookingMode === 'specific_pcs' && (
                <div className="rounded-lg bg-ink-50 p-3 text-sm">
                  <p className="font-medium text-ink-700">{tr('Выбранные ПК (')}{selectedPcs.length}):</p>
                  {selectedPcs.length === 0 ? (
                    <p className="mt-1 text-xs text-ink-500">{tr('Выберите один или несколько зелёных ПК на схеме зала.')}</p>
                  ) : (
                    <div className="mt-2 flex flex-wrap gap-1.5">
                      {selectedPcs.map((pc) => (
                        <Badge key={pc.workstationId} tone="warning">
                          {tr('ПК #')}{pc.workstationNumber}
                        </Badge>
                      ))}
                    </div>
                  )}
                </div>
              )}

              {club.amenities.length > 0 && (
                <div className="space-y-2 border-t border-ink-100 pt-3">
                  <p className="text-sm font-medium text-ink-700">{tr('Дополнительные услуги')}</p>
                  {club.amenities.map((a) => (
                    <Checkbox
                      key={a.id}
                      label={`${amenityTypes[a.amenityType] ?? a.amenityType}${a.additionalPrice > 0 ? ` (+${formatMoney(a.additionalPrice)})` : ''}`}
                      checked={selectedAmenityIds.includes(a.id)}
                      onChange={(e) =>
                        setSelectedAmenityIds((prev) => (e.target.checked ? [...prev, a.id] : prev.filter((x) => x !== a.id)))
                      }
                    />
                  ))}
                </div>
              )}

              <div className="flex justify-between border-t border-ink-100 pt-3 text-base font-bold text-ink-900">
                <span>{tr('Итого')}</span>
                <span>{formatMoney(totalPrice)}</span>
              </div>

              <Button
                className="w-full"
                size="lg"
                disabled={bookingMode === 'specific_pcs' && selectedPcs.length === 0}
                loading={bookMutation.isPending}
                onClick={() => {
                  if (status !== 'authenticated') {
                    navigate(`/login?returnUrl=${encodeURIComponent(`/clubs/${id}`)}`);
                    return;
                  }
                  bookMutation.mutate();
                }}
              >
                {tr('Забронировать')}
              </Button>
            </CardBody>
          </Card>
        </div>
      </div>

      <ReportModal open={reportOpen} onClose={() => setReportOpen(false)} entityType="stadium" entityId={club.id} title={tr('Пожаловаться на клуб')} />
    </Container>
  );
}
