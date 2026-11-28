import { useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Calendar, Clock, Flag, MapPin, ShieldCheck, Users } from 'lucide-react';
import { bookingsApi, meetingsApi, stadiumsApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle';
import { formatDateTime, formatMoney, formatTime, toLocalDateParam } from '@/shared/lib/format';
import { amenityTypes, sportTypeNames, weekdays } from '@/shared/lib/labels';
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
  Spinner,
  Stars,
  useToast,
} from '@/shared/ui';
import { FavoriteButton } from '@/features/shared/FavoriteButton';
import { PhotoGallery } from '@/features/shared/PhotoGallery';
import { ReportModal } from '@/features/shared/ReportModal';
import { ReviewSection } from '@/features/shared/ReviewSection';
import { VenueMap } from '@/features/shared/VenueMap';

export function StadiumDetailPage() {
  const { id = '' } = useParams();
  const { status } = useAuth();
  const navigate = useNavigate();
  const toast = useToast();
  const queryClient = useQueryClient();

  const [date, setDate] = useState(() => toLocalDateParam(new Date()));
  const [selectedStart, setSelectedStart] = useState<string | null>(null);
  const [selectedEnd, setSelectedEnd] = useState<string | null>(null);
  const [selectedAmenityIds, setSelectedAmenityIds] = useState<string[]>([]);
  const [prepaymentMode, setPrepaymentMode] = useState<'full' | 'half'>('full');
  const [reportOpen, setReportOpen] = useState(false);

  const { data: stadium, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.stadium(id),
    queryFn: () => stadiumsApi.get(id),
    enabled: Boolean(id),
  });

  useDocumentTitle(stadium?.name ?? 'Площадка');

  const slotsQuery = useQuery({
    queryKey: queryKeys.slots(id, date),
    queryFn: () => stadiumsApi.availableSlots(id, date),
    enabled: Boolean(id && date),
  });

  const meetingsQuery = useQuery({
    queryKey: queryKeys.stadiumMeetings(id),
    queryFn: () => meetingsApi.forStadium(id, { pageNumber: 1, pageSize: 5 }),
    enabled: Boolean(id),
  });

  const slots = useMemo(() => slotsQuery.data ?? [], [slotsQuery.data]);

  const toggleSlot = (startTime: string, endTime: string) => {
    if (!selectedStart || (selectedStart && selectedEnd && selectedStart !== selectedEnd)) {
      setSelectedStart(startTime);
      setSelectedEnd(endTime);
      return;
    }
    if (startTime < selectedStart) {
      setSelectedStart(startTime);
      setSelectedEnd(endTime);
    } else if (startTime === selectedStart) {
      setSelectedStart(null);
      setSelectedEnd(null);
    } else {
      // Проверяем, что все слоты в диапазоне свободны
      const inRange = slots.filter((s) => s.startTime >= selectedStart && s.endTime <= endTime);
      if (inRange.every((s) => s.isAvailable)) {
        setSelectedEnd(endTime);
      } else {
        setSelectedStart(startTime);
        setSelectedEnd(endTime);
      }
    }
  };

  const selectedSlots = useMemo(() => {
    if (!selectedStart || !selectedEnd) return [];
    return slots.filter((s) => s.startTime >= selectedStart && s.endTime <= selectedEnd);
  }, [slots, selectedStart, selectedEnd]);

  const basePrice = useMemo(() => selectedSlots.reduce((sum, s) => sum + s.price, 0), [selectedSlots]);
  const amenitiesPrice = useMemo(
    () =>
      (stadium?.amenities ?? [])
        .filter((a) => selectedAmenityIds.includes(a.id))
        .reduce((sum, a) => sum + a.additionalPrice, 0),
    [stadium, selectedAmenityIds],
  );
  const totalPrice = basePrice + amenitiesPrice;
  const prepaymentAmount = prepaymentMode === 'full' ? totalPrice : Math.round(totalPrice * 0.5);

  const bookMutation = useMutation({
    mutationFn: () => {
      if (!selectedStart || !selectedEnd) return Promise.reject(new Error('Выберите время'));
      return bookingsApi.create({
        stadiumId: id,
        startTime: selectedStart,
        endTime: selectedEnd,
        prepaymentAmount,
        bookingType: 'full_venue',
        amenityIds: selectedAmenityIds,
      });
    },
    onSuccess: () => {
      toast.success('Бронирование создано! Перейдите к оплате в разделе «Мои бронирования».');
      queryClient.invalidateQueries({ queryKey: queryKeys.slots(id, date) });
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] });
      navigate('/me/bookings');
    },
  });

  if (isLoading) return <PageLoader />;
  if (error || !stadium) {
    return (
      <Container className="py-12">
        <ErrorState error={error ?? new Error('Площадка не найдена')} onRetry={refetch} />
      </Container>
    );
  }

  return (
    <Container className="space-y-8 py-6 pb-16">
      <div className="flex flex-col gap-4 md:flex-row md:items-start md:justify-between">
        <div className="space-y-2">
          <div className="flex flex-wrap items-center gap-2">
            {stadium.sportTypeName && (
              <Badge tone="success">{sportTypeNames[stadium.sportTypeName.toLowerCase()] ?? stadium.sportTypeName}</Badge>
            )}
            {stadium.discountPercentage > 0 && <Badge tone="danger">Скидка {stadium.discountPercentage}%</Badge>}
            {!stadium.isApproved && <Badge tone="warning">На модерации</Badge>}
          </div>
          <h1 className="text-2xl font-bold text-ink-900 sm:text-3xl">{stadium.name}</h1>
          <div className="flex flex-wrap items-center gap-4 text-sm text-ink-500">
            <span className="inline-flex items-center gap-1">
              <MapPin className="size-4" />
              {stadium.city}, {stadium.address}
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Stars value={stadium.averageRating} />
              <span>
                {stadium.averageRating.toFixed(1)} ({stadium.totalReviews})
              </span>
            </span>
            <span className="inline-flex items-center gap-1">
              <Users className="size-4" />
              До {stadium.capacity} чел.
            </span>
          </div>
        </div>
        <div className="flex flex-wrap gap-2">
          <FavoriteButton stadiumId={stadium.id} />
          {status === 'authenticated' && (
            <Button variant="ghost" icon={<Flag className="size-4" />} onClick={() => setReportOpen(true)}>
              Пожаловаться
            </Button>
          )}
        </div>
      </div>

      <div className="grid gap-8 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          <PhotoGallery photos={stadium.photoUrls} alt={stadium.name} />

          <Card>
            <CardHeader title="Описание" />
            <CardBody className="space-y-4">
              <p className="whitespace-pre-line text-sm leading-relaxed text-ink-700">{stadium.description || 'Описание не указано.'}</p>
              {stadium.facilities && (
                <div className="rounded-lg bg-ink-50 p-3 text-sm text-ink-700">
                  <strong>Инфраструктура:</strong> {stadium.facilities}
                </div>
              )}
              <div className="flex items-center gap-2 text-xs text-ink-500">
                <ShieldCheck className="size-4 text-brand-600" />
                Бесплатная отмена за {stadium.freeCancellationHours} ч. до начала (возврат {stadium.refundPercentage}%)
              </div>
            </CardBody>
          </Card>

          {stadium.schedules.length > 0 && (
            <Card>
              <CardHeader title="Расписание работы" />
              <CardBody>
                <div className="grid gap-2 sm:grid-cols-2">
                  {stadium.schedules
                    .slice()
                    .sort((a, b) => a.dayOfWeek - b.dayOfWeek)
                    .map((sch) => (
                      <div key={sch.id} className="flex items-center justify-between rounded-lg bg-ink-50 px-3 py-2 text-sm">
                        <span className="font-medium text-ink-700">{weekdays[sch.dayOfWeek] ?? sch.dayOfWeek}</span>
                        <span className="text-ink-600">
                          {sch.openTime.slice(0, 5)} – {sch.closeTime.slice(0, 5)}
                        </span>
                      </div>
                    ))}
                </div>
              </CardBody>
            </Card>
          )}

          {stadium.amenities.length > 0 && (
            <Card>
              <CardHeader title="Дополнительные услуги" />
              <CardBody className="grid gap-2 sm:grid-cols-2">
                {stadium.amenities.map((a) => (
                  <div key={a.id} className="flex items-center justify-between rounded-lg border border-ink-100 p-3 text-sm">
                    <div>
                      <p className="font-medium text-ink-900">{amenityTypes[a.amenityType] ?? a.amenityType}</p>
                      {a.description && <p className="text-xs text-ink-500">{a.description}</p>}
                    </div>
                    <Badge tone="neutral">{a.additionalPrice > 0 ? `+${formatMoney(a.additionalPrice)}` : 'Бесплатно'}</Badge>
                  </div>
                ))}
              </CardBody>
            </Card>
          )}

          <VenueMap items={[stadium]} height="h-72" />

          {meetingsQuery.data && meetingsQuery.data.items.length > 0 && (
            <Card>
              <CardHeader title="Ближайшие открытые встречи на этой площадке" />
              <CardBody className="divide-y divide-ink-100">
                {meetingsQuery.data.items.map((m) => (
                  <div key={m.id} className="flex items-center justify-between py-2.5 first:pt-0 last:pb-0">
                    <div>
                      <Link to={`/meetings/${m.id}`} className="text-sm font-medium text-ink-900 hover:text-brand-600">
                        {m.title || 'Встреча'}
                      </Link>
                      <p className="text-xs text-ink-500">
                        {formatDateTime(m.matchTime)} • Игроки: {m.currentPlayers}/{m.maxPlayers}
                      </p>
                    </div>
                    <Link to={`/meetings/${m.id}`} className="text-xs font-medium text-brand-600 hover:underline">
                      Подробнее →
                    </Link>
                  </div>
                ))}
              </CardBody>
            </Card>
          )}

          <ReviewSection stadiumId={stadium.id} ownerId={stadium.ownerId} />
        </div>

        <div className="lg:sticky lg:top-24 lg:self-start">
          <Card>
            <CardHeader
              title="Бронирование"
              subtitle={`${formatMoney(stadium.pricePerHour)} / час`}
            />
            <CardBody className="space-y-4">
              <Field label="Дата">
                <Input
                  type="date"
                  min={toLocalDateParam(new Date())}
                  value={date}
                  onChange={(e) => {
                    setDate(e.target.value);
                    setSelectedStart(null);
                    setSelectedEnd(null);
                  }}
                />
              </Field>

              <div className="space-y-2">
                <p className="flex items-center gap-1.5 text-sm font-medium text-ink-700">
                  <Clock className="size-4" />
                  Доступные слоты
                </p>
                {slotsQuery.isLoading ? (
                  <div className="flex justify-center py-6">
                    <Spinner />
                  </div>
                ) : slots.length === 0 ? (
                  <p className="rounded-lg bg-ink-50 p-3 text-xs text-ink-500">На выбранную дату нет доступных слотов.</p>
                ) : (
                  <div className="grid grid-cols-3 gap-1.5">
                    {slots.map((slot) => {
                      const isSelected = Boolean(
                        selectedStart && selectedEnd && slot.startTime >= selectedStart && slot.endTime <= selectedEnd,
                      );
                      return (
                        <button
                          key={slot.startTime}
                          type="button"
                          disabled={!slot.isAvailable}
                          onClick={() => toggleSlot(slot.startTime, slot.endTime)}
                          className={`rounded-lg border px-2 py-2 text-xs font-medium transition-colors ${
                            !slot.isAvailable
                              ? 'cursor-not-allowed border-ink-100 bg-ink-100 text-ink-400 line-through'
                              : isSelected
                                ? 'border-brand-600 bg-brand-600 text-white'
                                : 'border-ink-200 bg-white text-ink-700 hover:border-brand-400 hover:bg-brand-50'
                          }`}
                        >
                          {formatTime(slot.startTime)}
                        </button>
                      );
                    })}
                  </div>
                )}
              </div>

              {stadium.amenities.length > 0 && (
                <div className="space-y-2 border-t border-ink-100 pt-3">
                  <p className="text-sm font-medium text-ink-700">Дополнительные опции</p>
                  {stadium.amenities.map((a) => (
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

              {selectedSlots.length > 0 && (
                <div className="space-y-3 rounded-xl bg-ink-50 p-3.5 text-sm">
                  <div className="flex items-center justify-between text-ink-600">
                    <span className="inline-flex items-center gap-1">
                      <Calendar className="size-4" />
                      Время
                    </span>
                    <span className="font-medium text-ink-900">
                      {formatTime(selectedStart)} – {formatTime(selectedEnd)}
                    </span>
                  </div>
                  <div className="flex justify-between text-ink-600">
                    <span>Аренда ({selectedSlots.length} ч.)</span>
                    <span>{formatMoney(basePrice)}</span>
                  </div>
                  {amenitiesPrice > 0 && (
                    <div className="flex justify-between text-ink-600">
                      <span>Доп. услуги</span>
                      <span>{formatMoney(amenitiesPrice)}</span>
                    </div>
                  )}
                  <div className="flex justify-between border-t border-ink-200 pt-2 text-base font-bold text-ink-900">
                    <span>Итого</span>
                    <span>{formatMoney(totalPrice)}</span>
                  </div>
                  <div className="flex gap-2 pt-1">
                    <button
                      type="button"
                      onClick={() => setPrepaymentMode('full')}
                      className={`flex-1 rounded-lg border px-2 py-1.5 text-xs font-medium ${
                        prepaymentMode === 'full' ? 'border-brand-600 bg-brand-50 text-brand-700' : 'border-ink-200 bg-white text-ink-600'
                      }`}
                    >
                      Полная оплата
                    </button>
                    <button
                      type="button"
                      onClick={() => setPrepaymentMode('half')}
                      className={`flex-1 rounded-lg border px-2 py-1.5 text-xs font-medium ${
                        prepaymentMode === 'half' ? 'border-brand-600 bg-brand-50 text-brand-700' : 'border-ink-200 bg-white text-ink-600'
                      }`}
                    >
                      Предоплата 50%
                    </button>
                  </div>
                </div>
              )}

              <Button
                className="w-full"
                size="lg"
                disabled={!selectedStart || !selectedEnd}
                loading={bookMutation.isPending}
                onClick={() => {
                  if (status !== 'authenticated') {
                    navigate(`/login?returnUrl=${encodeURIComponent(`/stadiums/${id}`)}`);
                    return;
                  }
                  bookMutation.mutate();
                }}
              >
                {selectedSlots.length > 0 ? `Забронировать (${formatMoney(prepaymentAmount)})` : 'Выберите время'}
              </Button>
            </CardBody>
          </Card>
        </div>
      </div>

      <ReportModal open={reportOpen} onClose={() => setReportOpen(false)} entityType="stadium" entityId={stadium.id} title="Пожаловаться на площадку" />
    </Container>
  );
}
