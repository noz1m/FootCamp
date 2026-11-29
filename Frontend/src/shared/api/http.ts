import { ApiError, defaultMessage, parseFieldErrors } from './errors';
import type { ApiEnvelope, Paged, PagedEnvelope, QueryParams } from './types';
import type { TokenDTOs } from './generated';
import { clearSession, getAccessToken, isExpiringSoon, setSession } from '../auth/session';

const REQUEST_TIMEOUT_MS = 30_000;

export interface RequestOptions {
  query?: QueryParams;
  body?: unknown;
  form?: FormData;
  signal?: AbortSignal;
  /** false — не добавлять токен и не пытаться обновить его (вход, регистрация) */
  auth?: boolean;
}

export function buildQuery(query?: QueryParams): string {
  if (!query) return '';
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value === undefined || value === null || value === '') continue;
    if (Array.isArray(value)) value.forEach((v) => params.append(key, String(v)));
    else params.append(key, String(value));
  }
  const text = params.toString();
  return text ? `?${text}` : '';
}

// ---------- обновление токена ----------
// Один общий запрос на все параллельные 401: иначе несколько запросов одновременно
// попытаются обменять один refresh-токен, и после ротации все, кроме первого, получат 401.
let refreshInFlight: Promise<boolean> | null = null;

// Между вкладками — Web Locks: refresh-токен ротируется, и две вкладки с одной cookie одновременно
// получили бы 401 во второй. Под замком вторая вкладка отправит уже обновлённую cookie.
const withCrossTabLock = <T>(fn: () => Promise<T>): Promise<T> =>
  typeof navigator !== 'undefined' && navigator.locks
    ? (navigator.locks.request('fc-auth-refresh', fn) as Promise<T>)
    : fn();

export function refreshSession(): Promise<boolean> {
  refreshInFlight ??= withCrossTabLock(async () => {
    try {
      const response = await fetch('/api/auth/refresh-token', {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'X-Auth-Mode': 'cookie' },
      });
      if (!response.ok) {
        clearSession();
        return false;
      }
      const envelope = (await response.json()) as ApiEnvelope<TokenDTOs>;
      if (!envelope.data) {
        clearSession();
        return false;
      }
      return setSession(envelope.data.accessToken, envelope.data.accessTokenExpiresAt) !== null;
    } catch {
      // сеть недоступна — сессию не трогаем, следующий запрос попробует снова
      return false;
    }
  }).finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

async function send(method: string, path: string, options: RequestOptions): Promise<Response> {
  const headers: Record<string, string> = { Accept: 'application/json' };
  let body: BodyInit | undefined;

  if (options.form) body = options.form;
  else if (options.body !== undefined) {
    headers['Content-Type'] = 'application/json';
    body = JSON.stringify(options.body);
  }

  if (options.auth !== false) {
    if (getAccessToken() && isExpiringSoon()) await refreshSession();
    const token = getAccessToken();
    if (token) headers.Authorization = `Bearer ${token}`;
  }

  const timeout = AbortSignal.timeout(REQUEST_TIMEOUT_MS);
  const signal = options.signal ? AbortSignal.any([options.signal, timeout]) : timeout;

  return fetch(path + buildQuery(options.query), { method, headers, body, signal, credentials: 'same-origin' });
}

async function readBody(response: Response): Promise<{ data: unknown; invalidJson: boolean }> {
  const text = await response.text();
  if (!text) return { data: null, invalidJson: false };
  try {
    return { data: JSON.parse(text), invalidJson: false };
  } catch {
    return { data: null, invalidJson: true };
  }
}

function toError(status: number, body: unknown): ApiError {
  const fieldErrors = parseFieldErrors(body);
  const envelopeMessage =
    body && typeof body === 'object' && 'message' in body && typeof body.message === 'string' ? body.message : null;
  const firstFieldError = Object.values(fieldErrors)[0];
  return new ApiError(status, envelopeMessage ?? firstFieldError ?? defaultMessage(status), fieldErrors);
}

async function execute(method: string, path: string, options: RequestOptions): Promise<unknown> {
  let response: Response;
  try {
    response = await send(method, path, options);
    // токен мог истечь между проверкой и ответом — одна попытка обновить и повторить
    if (response.status === 401 && options.auth !== false && getAccessToken() !== null) {
      if (await refreshSession()) response = await send(method, path, options);
    }
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError' && options.signal?.aborted) throw error;
    if (error instanceof DOMException && error.name === 'TimeoutError') throw new ApiError(408, defaultMessage(408));
    throw new ApiError(0, defaultMessage(0));
  }

  const { data: body, invalidJson } = await readBody(response);
  if (!response.ok) throw toError(response.status, body);
  if (invalidJson) throw new ApiError(503, defaultMessage(503));
  return body;
}

function unwrap<T>(body: unknown): T {
  const envelope = body as ApiEnvelope<T> | null;
  if (!envelope || typeof envelope !== 'object' || !('isSuccess' in envelope)) return body as T;
  if (!envelope.isSuccess) throw new ApiError(envelope.statusCode, envelope.message || defaultMessage(envelope.statusCode));
  return envelope.data as T;
}

export const http = {
  async get<T>(path: string, options: RequestOptions = {}) {
    return unwrap<T>(await execute('GET', path, options));
  },
  async post<T>(path: string, body?: unknown, options: RequestOptions = {}) {
    return unwrap<T>(await execute('POST', path, { ...options, body }));
  },
  async put<T>(path: string, body?: unknown, options: RequestOptions = {}) {
    return unwrap<T>(await execute('PUT', path, { ...options, body }));
  },
  async delete<T = boolean>(path: string, options: RequestOptions = {}) {
    return unwrap<T>(await execute('DELETE', path, options));
  },
  async upload<T>(path: string, form: FormData, options: RequestOptions = {}) {
    return unwrap<T>(await execute('POST', path, { ...options, form }));
  },
  async page<T>(path: string, options: RequestOptions = {}): Promise<Paged<T>> {
    const envelope = (await execute('GET', path, options)) as PagedEnvelope<T> | null;
    if (!envelope || typeof envelope !== 'object' || !('isSuccess' in envelope)) {
      throw new ApiError(503, defaultMessage(503));
    }
    if (!envelope.isSuccess) throw new ApiError(envelope.statusCode, envelope.message || defaultMessage(envelope.statusCode));
    return {
      items: envelope.data ?? [],
      totalRecords: envelope.totalRecords,
      totalPages: envelope.totalPages,
      pageNumber: envelope.pageNumber,
      pageSize: envelope.pageSize,
    };
  },
  /** Бинарный ответ (например, PNG с QR-кодом) */
  async blob(path: string, options: RequestOptions = {}) {
    const response = await send('GET', path, options);
    if (!response.ok) throw toError(response.status, (await readBody(response)).data);
    return response.blob();
  },
};
