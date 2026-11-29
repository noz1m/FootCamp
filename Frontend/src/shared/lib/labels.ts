import { tr } from '@/shared/i18n/tr';
// Подписи статусов и справочников на русском. Значения — как в API.
type Tone = 'neutral' | 'success' | 'warning' | 'danger' | 'info';

export interface Label {
  text: string;
  tone: Tone;
}

const make = (entries: Record<string, [string, Tone]>) =>
  Object.fromEntries(Object.entries(entries).map(([k, [text, tone]]) => [k, { text, tone }])) as Record<string, Label>;

export const bookingStatus = make({
  pending: [tr('Ожидает оплаты'), 'warning'],
  confirmed: [tr('Оплачено'), 'success'],
  completed: [tr('Завершено'), 'neutral'],
  cancelled: [tr('Отменено'), 'danger'],
});

export const paymentStatus = make({
  pending: [tr('Ожидает'), 'warning'],
  completed: [tr('Оплачен'), 'success'],
  failed: [tr('Ошибка'), 'danger'],
  refunded: [tr('Возврат'), 'info'],
});

export const meetingStatus = make({
  open: [tr('Набор открыт'), 'success'],
  full: [tr('Мест нет'), 'warning'],
  in_progress: [tr('Идёт'), 'info'],
  completed: [tr('Завершена'), 'neutral'],
  cancelled: [tr('Отменена'), 'danger'],
});

export const requestStatus = make({
  pending: [tr('На рассмотрении'), 'warning'],
  approved: [tr('Участник'), 'success'],
  rejected: [tr('Отклонена'), 'danger'],
  cancelled: [tr('Отменена'), 'neutral'],
  invited: [tr('Приглашён'), 'info'],
  accepted: [tr('Участник'), 'success'],
  declined: [tr('Отказался'), 'neutral'],
});

export const reportStatus = make({
  pending: [tr('Новая'), 'warning'],
  resolved: [tr('Решена'), 'success'],
  rejected: [tr('Отклонена'), 'neutral'],
});

export const tournamentStatus = make({
  in_progress: [tr('Идёт'), 'info'],
  completed: [tr('Завершён'), 'success'],
});

export const labelOf = (map: Record<string, Label>, value: string | null | undefined): Label =>
  (value && map[value]) || { text: value ?? '—', tone: 'neutral' };

export const workstationTypes: Record<string, string> = { standard: 'Standard', vip: 'VIP', console: 'Console' };

export const amenityTypes: Record<string, string> = {
  parking: tr('Парковка'),
  shower: tr('Душ'),
  locker_room: tr('Раздевалка'),
  equipment_rental: tr('Аренда инвентаря'),
  drinks_food: tr('Напитки и еда'),
  premium_headset: tr('Премиум-гарнитура'),
  tournaments: tr('Турниры'),
  big_screen: tr('Большой экран'),
  other: tr('Другое'),
};

export const sportTypeNames: Record<string, string> = {
  football: tr('Футбол'),
  volleyball: tr('Волейбол'),
  basketball: tr('Баскетбол'),
  tennis: tr('Теннис'),
  cybersport: tr('Киберспорт'),
};

export const tournamentFormats: Record<string, string> = {
  casual: 'Casual',
  '1v1': '1v1',
  '2v2': '2v2',
  '5v5': '5v5',
  tournament: tr('Турнир'),
};

export const bracketFormats: Record<string, string> = {
  single_elimination: 'Single Elimination',
  double_elimination: 'Double Elimination',
  round_robin: 'Round Robin',
};

export const skillLevels: Record<string, string> = { beginner: tr('Новичок'), intermediate: tr('Средний'), pro: tr('Про') };

export const reportReasons: Record<string, string> = {
  spam: tr('Спам'),
  fake: tr('Фейк'),
  abuse: tr('Оскорбления'),
  inappropriate: tr('Неуместный контент'),
  other: tr('Другое'),
};

export const notificationTypes: Record<string, string> = {
  booking_confirmed: tr('Бронирования'),
  booking_cancelled: tr('Отмена бронирований'),
  booking_reminder: tr('Напоминания о бронированиях'),
  payment_completed: tr('Платежи'),
  meeting_invite: tr('Приглашения на встречи'),
  invitation_response: tr('Ответы на приглашения и заявки'),
  meeting_cancelled: tr('Отмена встреч'),
  meeting_stream: tr('Трансляции встреч'),
  review_received: tr('Отзывы'),
  report_status: tr('Статус жалоб'),
  stadium_moderation: tr('Модерация объектов'),
};

export const weekdays = [tr('Воскресенье'), tr('Понедельник'), tr('Вторник'), tr('Среда'), tr('Четверг'), tr('Пятница'), tr('Суббота')];
export const weekdaysShort = [tr('Вс'), tr('Пн'), tr('Вт'), tr('Ср'), tr('Чт'), tr('Пт'), tr('Сб')];
