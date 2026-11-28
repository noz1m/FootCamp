import { ApiError, defaultMessage, parseFieldErrors } from '../errors';
import { http } from '../http';
import type { ConfirmEmailDTOs, LoginDTOs, PasswordChangeDTOs, RegisterDTOs, ResetDTOs, TokenDTOs } from '../generated';

// Веб-режим: refresh-токен приходит в httpOnly cookie, в теле его нет
const cookieMode = { 'X-Auth-Mode': 'cookie' };

async function postWithCookie<T>(path: string, body?: unknown): Promise<T> {
  const response = await fetch(path, {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json', ...cookieMode },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  let json: unknown = null;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {
    // не JSON (например, HTML-страница ошибки прокси)
  }
  if (!response.ok) {
    const message =
      json && typeof json === 'object' && 'message' in json && typeof json.message === 'string' ? json.message : null;
    const fields = parseFieldErrors(json);
    throw new ApiError(response.status, message ?? Object.values(fields)[0] ?? defaultMessage(response.status), fields);
  }
  return (json as { data: T }).data;
}

export const authApi = {
  login: (dto: LoginDTOs) => postWithCookie<TokenDTOs>('/api/auth/login', dto),
  logout: () => postWithCookie<boolean>('/api/auth/logout'),
  register: (dto: RegisterDTOs) => http.post<unknown>('/api/auth/register', dto, { auth: false }),
  forgotPassword: (email: string) => http.post<boolean>('/api/auth/forgot-password', undefined, { query: { email }, auth: false }),
  resetPassword: (dto: ResetDTOs) => http.post<boolean>('/api/auth/reset-password', dto, { auth: false }),
  confirmEmail: (dto: ConfirmEmailDTOs) => http.post<boolean>('/api/auth/confirm-email', dto, { auth: false }),
  resendConfirmation: (email: string) =>
    http.post<boolean>('/api/auth/resend-confirmation', undefined, { query: { email }, auth: false }),
  changePassword: (dto: PasswordChangeDTOs) => http.put<boolean>('/api/users/me/password', dto),
};
