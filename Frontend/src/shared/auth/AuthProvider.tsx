import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { authApi } from '../api/endpoints/auth';
import { usersApi } from '../api/endpoints/users';
import type { GetUserDTO, LoginDTOs } from '../api/generated';
import { refreshSession } from '../api/http';
import { queryKeys } from '../api/queryKeys';
import { clearSession, getSession, setSession, subscribe, type Role, type SessionUser } from './session';

type Status = 'loading' | 'authenticated' | 'anonymous';

interface AuthContextValue {
  status: Status;
  user: SessionUser | null;
  profile: GetUserDTO | undefined;
  hasRole: (...roles: Role[]) => boolean;
  login: (dto: LoginDTOs) => Promise<SessionUser>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

// Синхронизация вкладок: выход в одной вкладке — выход во всех
const channel = typeof BroadcastChannel !== 'undefined' ? new BroadcastChannel('fc-auth') : null;

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [user, setUser] = useState<SessionUser | null>(() => getSession()?.user ?? null);
  const [status, setStatus] = useState<Status>(() => (getSession() ? 'authenticated' : 'loading'));

  useEffect(
    () =>
      subscribe((session) => {
        setUser(session?.user ?? null);
        setStatus(session ? 'authenticated' : 'anonymous');
        if (!session) queryClient.removeQueries({ predicate: (q) => q.queryKey[0] !== 'public' });
      }),
    [queryClient],
  );

  // Восстановление сессии при загрузке: access-токена в памяти нет, пробуем refresh по httpOnly cookie
  useEffect(() => {
    if (getSession()) return;
    let cancelled = false;
    void refreshSession().then((ok) => {
      if (!cancelled && !ok) setStatus('anonymous');
    });
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    if (!channel) return;
    const onMessage = (event: MessageEvent<string>) => {
      if (event.data === 'logout') clearSession();
      if (event.data === 'login' && !getSession()) void refreshSession();
    };
    channel.addEventListener('message', onMessage);
    return () => channel.removeEventListener('message', onMessage);
  }, []);

  const { data: profile } = useQuery({
    queryKey: queryKeys.me,
    queryFn: usersApi.me,
    enabled: status === 'authenticated',
    staleTime: 5 * 60_000,
  });

  const login = useCallback(async (dto: LoginDTOs) => {
    const tokens = await authApi.login(dto);
    const sessionUser = setSession(tokens.accessToken, tokens.accessTokenExpiresAt);
    if (!sessionUser) throw new Error('Invalid token');
    channel?.postMessage('login');
    return sessionUser;
  }, []);

  const logout = useCallback(async () => {
    try {
      await authApi.logout(); // отзывает refresh-токен на сервере и удаляет cookie
    } finally {
      clearSession();
      queryClient.clear();
      channel?.postMessage('logout');
    }
  }, [queryClient]);

  const value = useMemo<AuthContextValue>(
    () => ({
      status,
      user,
      profile,
      hasRole: (...roles) => !!user && roles.some((r) => user.roles.includes(r)),
      login,
      logout,
    }),
    [status, user, profile, login, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used within AuthProvider');
  return ctx;
}
