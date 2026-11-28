// Подписи статусов и справочников на русском. Значения — как в API.
type Tone = 'neutral' | 'success' | 'warning' | 'danger' | 'info';

export interface Label {
  text: string;
  tone: Tone;
}

const make = (entries: Record<string, [string, Tone]>) =>
  Object.fromEntries(Object.entries(entries).map(([k, [text, tone]]) => [k, { text, tone }])) as Record<string, Label>;

export const bookingStatus = make({
  pending: ['Ожидает оплаты', 'warning'],
  confirmed: ['Оплачено', 'success'],
  completed: ['Завершено', 'neutral'],
  cancelled: ['Отменено', 'danger'],
});

export const paymentStatus = make({
  pending: ['Ожидает', 'warning'],
  completed: ['Оплачен', 'success'],
  failed: ['Ошибка', 'danger'],
  refunded: ['Возврат', 'info'],
});

export const meetingStatus = make({
  open: ['Набор открыт', 'success'],
  full: ['Мест нет', 'warning'],
  in_progress: ['Идёт', 'info'],
  completed: ['Завершена', 'neutral'],
  cancelled: ['Отменена', 'danger'],
});

export const requestStatus = make({
  pending: ['На рассмотрении', 'warning'],
  approved: ['Участник', 'success'],
  rejected: ['Отклонена', 'danger'],
  cancelled: ['Отменена', 'neutral'],
  invited: ['Приглашён', 'info'],
  accepted: ['Участник', 'success'],
  declined: ['Отказался', 'neutral'],
});

export const reportStatus = make({
  pending: ['Новая', 'warning'],
  resolved: ['Решена', 'success'],
  rejected: ['Отклонена', 'neutral'],
});

export const tournamentStatus = make({
  in_progress: ['Идёт', 'info'],
  completed: ['Завершён', 'success'],
});

export const labelOf = (map: Record<string, Label>, value: string | null | undefined): Label =>
  (value && map[value]) || { text: value ?? '—', tone: 'neutral' };

export const workstationTypes: Record<string, string> = { standard: 'Standard', vip: 'VIP', console: 'Console' };

export const amenityTypes: Record<string, string> = {
  parking: 'Парковка',
  shower: 'Душ',
  locker_room: 'Раздевалка',
  equipment_rental: 'Аренда инвентаря',
  drinks_food: 'Напитки и еда',
  premium_headset: 'Премиум-гарнитура',
  tournaments: 'Турниры',
  big_screen: 'Большой экран',
  other: 'Другое',
};

export const sportTypeNames: Record<string, string> = {
  football: 'Футбол',
  volleyball: 'Волейбол',
  basketball: 'Баскетбол',
  tennis: 'Теннис',
  cybersport: 'Киберспорт',
};

export const tournamentFormats: Record<string, string> = {
  casual: 'Casual',
  '1v1': '1v1',
  '2v2': '2v2',
  '5v5': '5v5',
  tournament: 'Турнир',
};

export const bracketFormats: Record<string, string> = {
  single_elimination: 'Single Elimination',
  double_elimination: 'Double Elimination',
  round_robin: 'Round Robin',
};

export const skillLevels: Record<string, string> = { beginner: 'Новичок', intermediate: 'Средний', pro: 'Про' };

export const reportReasons: Record<string, string> = {
  spam: 'Спам',
  fake: 'Фейк',
  abuse: 'Оскорбления',
  inappropriate: 'Неуместный контент',
  other: 'Другое',
};

export const notificationTypes: Record<string, string> = {
  booking_confirmed: 'Бронирования',
  booking_cancelled: 'Отмена бронирований',
  booking_reminder: 'Напоминания о бронированиях',
  payment_completed: 'Платежи',
  meeting_invite: 'Приглашения на встречи',
  invitation_response: 'Ответы на приглашения и заявки',
  meeting_cancelled: 'Отмена встреч',
  meeting_stream: 'Трансляции встреч',
  review_received: 'Отзывы',
  report_status: 'Статус жалоб',
  stadium_moderation: 'Модерация объектов',
};

export const weekdays = ['Воскресенье', 'Понедельник', 'Вторник', 'Среда', 'Четверг', 'Пятница', 'Суббота'];
export const weekdaysShort = ['Вс', 'Пн', 'Вт', 'Ср', 'Чт', 'Пт', 'Сб'];
