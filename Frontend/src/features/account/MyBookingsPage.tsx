import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Calendar, CreditCard, Monitor, Users, XCircle } from 'lucide-react';
import { bookingsApi, clubsApi, cybersportApi, meetingsApi, paymentsApi, type GetBookingDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { formatDate, formatMoney, formatTimeRange } from '@/shared/lib/format';
import { bookingStatus, labelOf, paymentStatus, skillLevels, tournamentFormats } from '@/shared/lib/labels';
import { isSafeCheckoutUrl } from '@/shared/lib/url';
import {
  Badge,
  Button,
  Card,
  CardBody,
  Checkbox,
  Container,
  EmptyState,
  ErrorState,
  Field,
  Input,
  Modal,
  PageHeader,
  Pagination,
  Select,
  Spinner,
  StatusBadge,
  Tabs,
  Textarea,
  useToast,
} from '@/shared/ui';

type Tab = 'upcoming' | 'all' | 'past';

export function MyBookingsPage() {
  const [tab, setTab] = useState<Tab>('upcoming');
  const [page, setPage] = useState(1);
  const [cancelling, setCancelling] = useState<GetBookingDTOs | null>(null);
  const [paying, setPaying] = useState<GetBookingDTOs | null>(null);
  const [creatingMeeting, setCreatingMeeting] = useState<GetBookingDTOs | null>(null);

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: queryKeys.myBookings(tab, page),
    queryFn: () => {
      const p = { pageNumber: page, pageSize: 10 };
      if (tab === 'upcoming') return bookingsApi.upcoming(p);
      if (tab === 'past') return bookingsApi.past(p);
      return bookingsApi.mine(p);
    },
  });

  return (
    <Container className="pb-12">
      <PageHeader title="Мои бронирования" subtitle="История бронирований, оплата, отмена и создание встреч" />

      <Tabs
        value={tab}
        onChange={(v) => {
          setTab(v);
          setPage(1);
        }}
        items={[
          { value: 'upcoming', label: 'Предстоящие' },
          { value: 'all', label: 'Все' },
          { value: 'past', label: 'Прошедшие' },
        ]}
        className="mb-6"
      />

      {isLoading ? (
        <div className="flex justify-center py-12">
          <Spinner />
        </div>
      ) : error ? (
        <ErrorState error={error} onRetry={refetch} />
      ) : !data || data.items.length === 0 ? (
        <EmptyState
          title="Бронирований нет"
          description="Выберите площадку или компьютерный клуб в каталоге."
          action={
            <Link to="/" className="text-sm font-medium text-brand-600 hover:underline">
              Перейти в каталог →
            </Link>
          }
        />
      ) : (
        <div className="space-y-4">
          {data.items.map((b) => (
            <Card key={b.id}>
              <CardBody className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                <div className="space-y-1.5">
                  <div className="flex flex-wrap items-center gap-2">
                    <Link
                      to={b.bookingType === 'specific_pcs' ? `/clubs/${b.stadiumId}` : `/stadiums/${b.stadiumId}`}
                      className="text-base font-semibold text-ink-900 hover:text-brand-600"
                    >
                      {b.stadiumName}
                    </Link>
                    <StatusBadge label={labelOf(bookingStatus, b.status)} />
                    {b.paymentStatus && <StatusBadge label={labelOf(paymentStatus, b.paymentStatus)} />}
                  </div>
                  <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-ink-500">
                    <span className="inline-flex items-center gap-1.5">
                      <Calendar className="size-4" />
                      {formatDate(b.startTime)}, {formatTimeRange(b.startTime, b.endTime)}
                    </span>
                    {b.workstationNumbers.length > 0 && (
                      <span className="inline-flex items-center gap-1.5">
                        <Monitor className="size-4" />
                        ПК: {b.workstationNumbers.map((n) => `#${n}`).join(', ')}
                      </span>
                    )}
                  </div>
                  {b.amenities.length > 0 && (
                    <div className="flex flex-wrap gap-1.5">
                      {b.amenities.map((a) => (
                        <Badge key={a} tone="neutral">
                          {a}
                        </Badge>
                      ))}
                    </div>
                  )}
                  <p className="text-sm font-medium text-ink-900">
                    Итого: {formatMoney(b.totalPrice)}
                    {b.prepaymentAmount > 0 && b.prepaymentAmount < b.totalPrice && (
                      <span className="ml-2 text-xs font-normal text-ink-500">(предоплата: {formatMoney(b.prepaymentAmount)})</span>
                    )}
                    {b.refundAmount ? (
                      <span className="ml-2 text-xs font-normal text-brand-700">Возврат: {formatMoney(b.refundAmount)}</span>
                    ) : null}
                  </p>
                </div>

                <div className="flex flex-wrap gap-2">
                  {b.status === 'pending' && (
                    <Button size="sm" icon={<CreditCard className="size-4" />} onClick={() => setPaying(b)}>
                      Оплатить
                    </Button>
                  )}
                  {(b.status === 'pending' || b.status === 'confirmed') && (
                    <>
                      <Button size="sm" variant="secondary" icon={<Users className="size-4" />} onClick={() => setCreatingMeeting(b)}>
                        Создать встречу
                      </Button>
                      <Button size="sm" variant="outline" icon={<XCircle className="size-4" />} onClick={() => setCancelling(b)}>
                        Отменить
                      </Button>
                    </>
                  )}
                </div>
              </CardBody>
            </Card>
          ))}
          <Pagination page={page} totalPages={data.totalPages} onChange={setPage} />
        </div>
      )}

      {cancelling && <CancelBookingModal booking={cancelling} onClose={() => setCancelling(null)} />}
      {paying && <PayBookingModal booking={paying} onClose={() => setPaying(null)} />}
      {creatingMeeting && <CreateMeetingModal booking={creatingMeeting} onClose={() => setCreatingMeeting(null)} />}
    </Container>
  );
}

function CancelBookingModal({ booking, onClose }: { booking: GetBookingDTOs; onClose: () => void }) {
  const [reason, setReason] = useState('');
  const toast = useToast();
  const queryClient = useQueryClient();

  const cancel = useMutation({
    mutationFn: () => bookingsApi.cancel(booking.id, reason.trim() || undefined),
    onSuccess: () => {
      toast.success('Бронирование отменено');
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] });
      onClose();
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title="Отмена бронирования"
      size="sm"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            Назад
          </Button>
          <Button variant="danger" loading={cancel.isPending} onClick={() => cancel.mutate()}>
            Отменить бронь
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <p className="text-sm text-ink-700">
          Вы отменяете бронирование <strong>{booking.stadiumName}</strong> на {formatDate(booking.startTime)}. Условия возврата зависят от правил владельца.
        </p>
        <Field label="Причина отмены (необязательно)">
          <Textarea value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Изменились планы..." />
        </Field>
      </div>
    </Modal>
  );
}

function PayBookingModal({ booking, onClose }: { booking: GetBookingDTOs; onClose: () => void }) {
  const defaultAmount = booking.prepaymentAmount > 0 ? booking.prepaymentAmount : booking.totalPrice;
  const [amount, setAmount] = useState(String(defaultAmount));
  const [paymentMethod, setPaymentMethod] = useState('card');
  const toast = useToast();
  const queryClient = useQueryClient();

  const pay = useMutation({
    mutationFn: async () => {
      const created = await paymentsApi.create({
        bookingId: booking.id,
        amount: Number(amount),
        paymentMethod,
      });
      if (created.checkoutUrl && isSafeCheckoutUrl(created.checkoutUrl)) {
        window.location.assign(created.checkoutUrl);
        return created;
      }
      // Песочница шлюза: подтверждаем оплату сразу
      return paymentsApi.confirm({
        paymentId: created.id,
        transactionId: created.transactionId ?? `sandbox-${created.id}`,
        isSuccess: true,
      });
    },
    onSuccess: () => {
      toast.success('Оплата прошла успешно!');
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] });
      queryClient.invalidateQueries({ queryKey: ['my-payments'] });
      onClose();
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title="Оплата бронирования"
      size="sm"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            Отмена
          </Button>
          <Button loading={pay.isPending} onClick={() => pay.mutate()}>
            Оплатить {formatMoney(Number(amount))}
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Field label="Сумма оплаты (сум)" hint={`Полная стоимость: ${formatMoney(booking.totalPrice)}`}>
          <Input type="number" min={1} max={booking.totalPrice} value={amount} onChange={(e) => setAmount(e.target.value)} />
        </Field>
        <Field label="Способ оплаты">
          <Select value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}>
            <option value="card">Банковская карта</option>
            <option value="paypal">PayPal</option>
            <option value="click">Click / Payme</option>
          </Select>
        </Field>
      </div>
    </Modal>
  );
}

function CreateMeetingModal({ booking, onClose }: { booking: GetBookingDTOs; onClose: () => void }) {
  const navigate = useNavigate();
  const toast = useToast();
  const queryClient = useQueryClient();
  const [title, setTitle] = useState(`Игра в ${booking.stadiumName}`);
  const [description, setDescription] = useState('');
  const [maxPlayers, setMaxPlayers] = useState('10');
  const [pricePerPlayer, setPricePerPlayer] = useState('0');
  const [isPublic, setIsPublic] = useState(true);
  const [tournamentFormat, setTournamentFormat] = useState('casual');
  const [skillLevel, setSkillLevel] = useState('intermediate');
  const [gameId, setGameId] = useState('');

  const { data: clubGames = [] } = useQuery({
    queryKey: ['public', 'games', booking.stadiumId],
    queryFn: () => clubsApi.games(booking.stadiumId).catch(() => []),
    enabled: booking.bookingType === 'specific_pcs',
  });

  const create = useMutation({
    mutationFn: () => {
      const dto = {
        stadiumId: booking.stadiumId,
        bookingId: booking.id,
        matchTime: booking.startTime,
        title: title.trim(),
        description: description.trim() || null,
        maxPlayers: Number(maxPlayers),
        pricePerPlayer: Number(pricePerPlayer),
        isPublic,
        gameId: gameId || null,
        tournamentFormat,
        skillLevel,
      };
      return gameId ? cybersportApi.createMeeting(dto) : meetingsApi.create(dto);
    },
    onSuccess: (meeting) => {
      toast.success('Встреча создана!');
      queryClient.invalidateQueries({ queryKey: ['my-meetings'] });
      onClose();
      navigate(`/meetings/${meeting.id}`);
    },
  });

  return (
    <Modal
      open
      onClose={onClose}
      title="Создать встречу на основе брони"
      footer={
        <>
          <Button variant="outline" onClick={onClose}>
            Отмена
          </Button>
          <Button loading={create.isPending} disabled={!title.trim()} onClick={() => create.mutate()}>
            Создать встречу
          </Button>
        </>
      }
    >
      <div className="space-y-4">
        <Field label="Название встречи" required>
          <Input value={title} onChange={(e) => setTitle(e.target.value)} />
        </Field>
        {clubGames.length > 0 && (
          <Field label="Игра (для киберспортивной встречи)">
            <Select value={gameId} onChange={(e) => setGameId(e.target.value)}>
              <option value="">Без привязки к игре</option>
              {clubGames
                .filter((g) => g.isInstalled)
                .map((g) => (
                  <option key={g.id} value={g.id}>
                    {g.gameName}
                  </option>
                ))}
            </Select>
          </Field>
        )}
        <Field label="Описание">
          <Textarea value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Правила, формат, что взять с собой..." />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Макс. игроков" required>
            <Input type="number" min={2} max={100} value={maxPlayers} onChange={(e) => setMaxPlayers(e.target.value)} />
          </Field>
          <Field label="Взнос с игрока (сум)">
            <Input type="number" min={0} value={pricePerPlayer} onChange={(e) => setPricePerPlayer(e.target.value)} />
          </Field>
        </div>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field label="Формат">
            <Select value={tournamentFormat} onChange={(e) => setTournamentFormat(e.target.value)}>
              {Object.entries(tournamentFormats).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Уровень игроков">
            <Select value={skillLevel} onChange={(e) => setSkillLevel(e.target.value)}>
              {Object.entries(skillLevels).map(([k, v]) => (
                <option key={k} value={k}>
                  {v}
                </option>
              ))}
            </Select>
          </Field>
        </div>
        <Checkbox label="Публичная встреча (видна всем в поиске)" checked={isPublic} onChange={(e) => setIsPublic(e.target.checked)} />
      </div>
    </Modal>
  );
}
