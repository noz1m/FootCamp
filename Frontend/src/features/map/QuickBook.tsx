import { useMemo, useState } from 'react';
import { useLocation } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, Minus, Plus } from 'lucide-react';
import { bookingsApi, clubsApi, stadiumsApi, type GetStadiumDTOs } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { tr } from '@/shared/i18n/tr';
import { cn } from '@/shared/lib/cn';
import { formatMoney, formatTime, formatWeekday, toLocalDateParam } from '@/shared/lib/format';
// подтверждение показывает сама карточка (Success), без всплывающего уведомления поверх неё
import { Button, ButtonLink, InlineError, Spinner } from '@/shared/ui';

/** Ближайшие 7 дней — выбор даты одним касанием */
function useDays() {
  return useMemo(
    () =>
      Array.from({ length: 7 }, (_, i) => {
        const d = new Date();
        d.setDate(d.getDate() + i);
        return { value: toLocalDateParam(d), label: i === 0 ? tr('Сегодня') : i === 1 ? tr('Завтра') : formatWeekday(d) };
      }),
    [],
  );
}

function DayChips({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const days = useDays();
  return (
    <div role="radiogroup" aria-label={tr('Дата')} className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1">
      {days.map((d) => (
        <button key={d.value} type="button" role="radio" aria-checked={d.value === value} onClick={() => onChange(d.value)} className="chip shrink-0" aria-pressed={d.value === value}>
          {d.label}
        </button>
      ))}
    </div>
  );
}

function Stepper({ label, value, min, max, onChange, suffix }: { label: string; value: number; min: number; max: number; onChange: (v: number) => void; suffix?: string }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="text-sm font-semibold text-ink-2">{label}</span>
      <div className="flex items-center gap-1">
        <button type="button" className="flex size-11 items-center justify-center rounded-full border border-rule disabled:opacity-45" onClick={() => onChange(value - 1)} disabled={value <= min} aria-label={tr('Меньше')}>
          <Minus className="size-4" aria-hidden />
        </button>
        <span className="mono w-14 text-center text-base text-ink" aria-live="polite">
          {value}
          {suffix ? ` ${suffix}` : ''}
        </span>
        <button type="button" className="flex size-11 items-center justify-center rounded-full border border-rule disabled:opacity-45" onClick={() => onChange(value + 1)} disabled={value >= max} aria-label={tr('Больше')}>
          <Plus className="size-4" aria-hidden />
        </button>
      </div>
    </div>
  );
}

function Success({ onDone }: { onDone: () => void }) {
  return (
    <div className="flex flex-col items-center gap-3 rounded-xl bg-success-bg p-5 text-center" role="status">
      <CheckCircle2 className="size-8 text-success" aria-hidden />
      <p className="font-bold text-ink">{tr('Бронь создана!')}</p>
      <p className="text-sm text-ink-2">{tr('Оплатите её в течение времени, указанного в правилах объекта, иначе бронь отменится автоматически.')}</p>
      <div className="flex flex-wrap justify-center gap-2">
        <ButtonLink to="/me/bookings" size="sm">
          {tr('Перейти к оплате')}
        </ButtonLink>
        <Button variant="ghost" size="sm" onClick={onDone}>
          {tr('Забронировать ещё')}
        </Button>
      </div>
    </div>
  );
}

function LoginFirst() {
  const { pathname, search } = useLocation();
  // после входа вернёмся на карту с открытой бронью этого объекта
  const back = new URLSearchParams(search);
  back.set('book', '1');
  return (
    <div className="space-y-3 rounded-xl bg-surface-2 p-4 text-center">
      <p className="text-sm text-ink-2">{tr('Чтобы забронировать, войдите в аккаунт — это займёт минуту.')}</p>
      <ButtonLink to={`/login?returnUrl=${encodeURIComponent(`${pathname}?${back.toString()}`)}`} className="w-full">
        {tr('Войти и забронировать')}
      </ButtonLink>
    </div>
  );
}

// ---------------- Площадка: слоты ----------------
function StadiumQuickBook({ venue }: { venue: GetStadiumDTOs }) {
  const queryClient = useQueryClient();
  const [date, setDate] = useState(() => toLocalDateParam(new Date()));
  const [start, setStart] = useState<string | null>(null);
  const [end, setEnd] = useState<string | null>(null);
  const [prepay, setPrepay] = useState<'full' | 'half'>('full');
  const [done, setDone] = useState(false);

  const slotsQuery = useQuery({
    queryKey: queryKeys.slots(venue.id, date),
    queryFn: () => stadiumsApi.availableSlots(venue.id, date),
  });
  const now = Date.now();
  const slots = useMemo(() => (slotsQuery.data ?? []).filter((s) => new Date(s.startTime).getTime() > now), [slotsQuery.data, now]);

  const pick = (s: { startTime: string; endTime: string }) => {
    // первый тап — начало; второй (позже) — продление, если все слоты между ними свободны
    if (start && end && start === slots.find((x) => x.endTime === end)?.startTime && s.startTime > start) {
      const range = slots.filter((x) => x.startTime >= start && x.endTime <= s.endTime);
      if (range.every((x) => x.isAvailable)) {
        setEnd(s.endTime);
        return;
      }
    }
    if (start === s.startTime) {
      setStart(null);
      setEnd(null);
      return;
    }
    setStart(s.startTime);
    setEnd(s.endTime);
  };

  const chosen = start && end ? slots.filter((x) => x.startTime >= start && x.endTime <= end) : [];
  const total = chosen.reduce((sum, s) => sum + s.price, 0);
  const prepayment = prepay === 'full' ? total : Math.round(total * 0.5);

  const book = useMutation({
    mutationFn: () =>
      start && end
        ? bookingsApi.create({ stadiumId: venue.id, startTime: start, endTime: end, prepaymentAmount: prepayment, bookingType: 'full_venue', amenityIds: [] })
        : Promise.reject(new Error(tr('Выберите время'))),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.slots(venue.id, date) });
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] });
      setDone(true);
    },
  });

  if (done)
    return (
      <Success
        onDone={() => {
          setDone(false);
          setStart(null);
          setEnd(null);
        }}
      />
    );

  return (
    <div className="space-y-4">
      <DayChips
        value={date}
        onChange={(v) => {
          setDate(v);
          setStart(null);
          setEnd(null);
        }}
      />
      {slotsQuery.isLoading ? (
        <div className="flex justify-center py-6">
          <Spinner />
        </div>
      ) : slots.length === 0 ? (
        <p className="rounded-lg bg-surface-2 p-3 text-sm text-muted">{tr('На выбранную дату нет доступных слотов.')}</p>
      ) : (
        <>
          <p className="text-xs text-muted">{tr('Нажмите на начало, затем на последний час — выберется весь интервал.')}</p>
          <div className="grid grid-cols-4 gap-2">
            {slots.map((s) => {
              const isChosen = chosen.some((c) => c.startTime === s.startTime);
              return (
                <button
                  key={s.startTime}
                  type="button"
                  disabled={!s.isAvailable}
                  onClick={() => pick(s)}
                  className="seat text-sm"
                  data-state={!s.isAvailable ? 'busy' : isChosen ? 'selected' : 'free'}
                  aria-pressed={s.isAvailable ? isChosen : undefined}
                  aria-label={`${formatTime(s.startTime)}${s.isAvailable ? '' : ` — ${tr('Занято')}`}`}
                >
                  {formatTime(s.startTime)}
                </button>
              );
            })}
          </div>
        </>
      )}

      {chosen.length > 0 && (
        <div className="space-y-3 border-t border-rule-soft pt-3">
          <div role="radiogroup" aria-label={tr('Способ оплаты')} className="flex gap-2">
            {(['full', 'half'] as const).map((p) => (
              <button key={p} type="button" role="radio" aria-checked={prepay === p} aria-pressed={prepay === p} onClick={() => setPrepay(p)} className="chip flex-1 justify-center">
                {p === 'full' ? tr('Полная оплата') : tr('Предоплата 50%')}
              </button>
            ))}
          </div>
          <div className="flex items-baseline justify-between">
            <span className="text-sm text-ink-2">
              {formatTime(start)}–{formatTime(end)} · {chosen.length} {tr('ч.')}
            </span>
            <span className="mono text-xl text-ink">{formatMoney(total)}</span>
          </div>
          <InlineError error={book.error} />
          <Button className="w-full" size="lg" loading={book.isPending} onClick={() => book.mutate()}>
            {tr('Забронировать ({0})', formatMoney(prepayment))}
          </Button>
        </div>
      )}
    </div>
  );
}

// ---------------- Клуб: время + количество ПК ----------------
function ClubQuickBook({ venue }: { venue: GetStadiumDTOs }) {
  const queryClient = useQueryClient();
  const [date, setDate] = useState(() => toLocalDateParam(new Date()));
  const [time, setTime] = useState(() => `${String(Math.min(23, new Date().getHours() + 1)).padStart(2, '0')}:00`);
  const [hours, setHours] = useState(2);
  const [pcs, setPcs] = useState(1);
  const [wholeClub, setWholeClub] = useState(false);
  const [done, setDone] = useState(false);

  const availabilityQuery = useQuery({
    queryKey: queryKeys.clubAvailability(venue.id, date, time, hours, undefined),
    queryFn: () => clubsApi.availability(venue.id, date, time, hours),
  });
  const free = useMemo(() => (availabilityQuery.data ?? []).filter((p) => p.status === 'free').sort((a, b) => a.pricePerHour - b.pricePerHour || a.workstationNumber - b.workstationNumber), [availabilityQuery.data]);
  const all = availabilityQuery.data ?? [];
  const count = Math.min(pcs, free.length);
  const picked = free.slice(0, count); // самые выгодные свободные места
  const wholeAvailable = all.length > 0 && free.length === all.length;
  const total = wholeClub
    ? (venue.fullVenuePricePerHour ?? venue.pricePerHour * Math.max(1, all.length)) * hours
    : picked.reduce((sum, p) => sum + p.pricePerHour * hours, 0);
  const startDate = new Date(`${date}T${time}:00`);
  const inPast = startDate.getTime() <= Date.now();

  const book = useMutation({
    mutationFn: () =>
      bookingsApi.create({
        stadiumId: venue.id,
        startTime: startDate.toISOString(),
        endTime: new Date(startDate.getTime() + hours * 3600_000).toISOString(),
        prepaymentAmount: total,
        bookingType: wholeClub ? 'full_venue' : 'specific_pcs',
        workstationIds: wholeClub ? [] : picked.map((p) => p.workstationId),
        amenityIds: [],
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['public', 'club-availability', venue.id] });
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] });
      setDone(true);
    },
  });

  if (done) return <Success onDone={() => setDone(false)} />;

  return (
    <div className="space-y-4">
      <DayChips value={date} onChange={setDate} />
      <div className="flex items-center justify-between gap-3">
        <label htmlFor="qb-time" className="text-sm font-semibold text-ink-2">
          {tr('Начало')}
        </label>
        <select id="qb-time" className="control !w-28" value={time} onChange={(e) => setTime(e.target.value)}>
          {Array.from({ length: 24 }, (_, h) => `${String(h).padStart(2, '0')}:00`).map((t) => (
            <option key={t} value={t}>
              {t}
            </option>
          ))}
        </select>
      </div>
      <Stepper label={tr('Часов')} value={hours} min={1} max={12} onChange={setHours} />
      <div role="radiogroup" aria-label={tr('Что бронируем')} className="flex gap-2">
        <button type="button" role="radio" aria-checked={!wholeClub} aria-pressed={!wholeClub} onClick={() => setWholeClub(false)} className="chip flex-1 justify-center">
          {tr('Отдельные ПК')}
        </button>
        <button type="button" role="radio" aria-checked={wholeClub} aria-pressed={wholeClub} onClick={() => setWholeClub(true)} className="chip flex-1 justify-center" disabled={!wholeAvailable}>
          {tr('Весь клуб целиком')}
        </button>
      </div>
      {!wholeClub && <Stepper label={tr('Количество ПК')} value={pcs} min={1} max={Math.max(1, free.length)} onChange={setPcs} />}

      <p className={cn('text-sm', free.length === 0 ? 'text-danger' : 'text-muted')} aria-live="polite">
        {availabilityQuery.isLoading
          ? tr('Проверяем свободные места…')
          : inPast
            ? tr('Выберите время в будущем.')
            : tr('Свободно {0} из {1} ПК на это время', free.length, all.length)}
      </p>

      <div className="space-y-3 border-t border-rule-soft pt-3">
        <div className="flex items-baseline justify-between">
          <span className="text-sm text-ink-2">
            {wholeClub ? tr('Весь клуб целиком') : tr('{0} ПК', count)} · {hours} {tr('ч.')}
          </span>
          <span className="mono text-xl text-ink">{formatMoney(total)}</span>
        </div>
        <InlineError error={book.error} />
        <Button
          className="w-full"
          size="lg"
          loading={book.isPending}
          disabled={inPast || availabilityQuery.isLoading || (wholeClub ? !wholeAvailable : count === 0)}
          onClick={() => book.mutate()}
        >
          {tr('Забронировать ({0})', formatMoney(total))}
        </Button>
      </div>
    </div>
  );
}

export function QuickBook({ venue }: { venue: GetStadiumDTOs }) {
  const { status } = useAuth();
  if (status === 'loading') return <Spinner />;
  if (status !== 'authenticated') return <LoginFirst />;
  return venue.venueType === 'computer_club' ? <ClubQuickBook venue={venue} /> : <StadiumQuickBook venue={venue} />;
}

