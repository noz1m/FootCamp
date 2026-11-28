// Сессия в памяти вкладки. Access-токен не попадает в localStorage/sessionStorage — XSS не может его «унести» навсегда.
// Refresh-токен — только в httpOnly cookie (fc_refresh), JavaScript его не видит.

export type Role = 'Admin' | 'Manager' | 'User';

export interface SessionUser {
  id: string;
  email: string;
  roles: Role[];
}

interface Session {
  accessToken: string;
  expiresAt: number; // ms epoch
  user: SessionUser;
}

type Listener = (session: Session | null) => void;

let current: Session | null = null;
const listeners = new Set<Listener>();

const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';
const ID_CLAIM = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier';
const EMAIL_CLAIM = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress';

// Payload JWT читаем только для UI (меню по ролям). Права всегда проверяет сервер.
export function decodeJwt(token: string): Record<string, unknown> | null {
  const part = token.split('.')[1];
  if (!part) return null;
  try {
    const base64 = part.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(part.length / 4) * 4, '=');
    const json = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + c.charCodeAt(0).toString(16).padStart(2, '0'))
        .join(''),
    );
    const payload: unknown = JSON.parse(json);
    return payload && typeof payload === 'object' ? (payload as Record<string, unknown>) : null;
  } catch {
    return null;
  }
}

const KNOWN_ROLES: Role[] = ['Admin', 'Manager', 'User'];

export function userFromToken(token: string): SessionUser | null {
  const payload = decodeJwt(token);
  if (!payload) return null;
  const id = payload[ID_CLAIM] ?? payload.nameid ?? payload.sub;
  if (typeof id !== 'string') return null;
  const rawRoles = payload[ROLE_CLAIM] ?? payload.role ?? [];
  const roles = (Array.isArray(rawRoles) ? rawRoles : [rawRoles]).filter((r): r is Role =>
    KNOWN_ROLES.includes(r as Role),
  );
  const email = payload[EMAIL_CLAIM] ?? payload.email;
  return { id, email: typeof email === 'string' ? email : '', roles };
}

export function setSession(accessToken: string, expiresAtIso: string): SessionUser | null {
  const user = userFromToken(accessToken);
  if (!user) {
    clearSession();
    return null;
  }
  const expiresAt = Date.parse(expiresAtIso);
  current = { accessToken, expiresAt: Number.isFinite(expiresAt) ? expiresAt : Date.now() + 15 * 60_000, user };
  listeners.forEach((l) => l(current));
  return user;
}

export function clearSession() {
  if (!current) return;
  current = null;
  listeners.forEach((l) => l(null));
}

export const getSession = () => current;
export const getAccessToken = () => current?.accessToken ?? null;

export function subscribe(listener: Listener) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

// true, если токен истекает в ближайшие marginMs
export const isExpiringSoon = (marginMs = 60_000) => !current || current.expiresAt - Date.now() < marginMs;
