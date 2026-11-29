import { tr } from '@/shared/i18n/tr';
// Ошибка API: статус, текст для пользователя и ошибки по полям (валидация ASP.NET)
export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: Record<string, string>;

  constructor(status: number, message: string, fieldErrors: Record<string, string> = {}) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fieldErrors = fieldErrors;
  }

  get isUnauthorized() {
    return this.status === 401;
  }
  get isForbidden() {
    return this.status === 403;
  }
  get isNotFound() {
    return this.status === 404;
  }
  get isNetwork() {
    return this.status === 0;
  }
}

const STATUS_MESSAGES: Record<number, string> = {
  0: tr('Нет соединения с сервером. Проверьте интернет и попробуйте снова.'),
  400: tr('Проверьте введённые данные.'),
  401: tr('Сессия истекла. Войдите снова.'),
  403: tr('Недостаточно прав для этого действия.'),
  404: tr('Не найдено.'),
  408: tr('Сервер долго не отвечает. Попробуйте ещё раз.'),
  409: tr('Конфликт: данные изменились или время уже занято.'),
  413: tr('Файл слишком большой.'),
  429: tr('Слишком много запросов. Подождите минуту и повторите.'),
  502: tr('Внешний сервис (например, оплата) временно недоступен.'),
  503: tr('Сервис временно недоступен.'),
};

export const defaultMessage = (status: number) =>
  STATUS_MESSAGES[status] ?? (status >= 500 ? tr('Ошибка сервера. Мы уже разбираемся — попробуйте позже.') : tr('Что-то пошло не так.'));

// ASP.NET: { errors: { "Email": ["..."], "$.amenityIds[0]": ["..."] } } → { email: "..." }
export function parseFieldErrors(body: unknown): Record<string, string> {
  if (!body || typeof body !== 'object' || !('errors' in body)) return {};
  const errors = (body as { errors: unknown }).errors;
  if (!errors || typeof errors !== 'object') return {};

  const result: Record<string, string> = {};
  for (const [key, value] of Object.entries(errors as Record<string, unknown>)) {
    const message = Array.isArray(value) ? value.find((v): v is string => typeof v === 'string') : undefined;
    if (!message) continue;
    const field = key.replace(/^\$\./, '').replace(/\[\d+\]$/, '');
    const camel = field.charAt(0).toLowerCase() + field.slice(1);
    if (!(camel in result)) result[camel] = message;
  }
  return result;
}

export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  if (error instanceof Error && error.name === 'AbortError') return tr('Запрос отменён.');
  return tr('Что-то пошло не так. Попробуйте ещё раз.');
}
