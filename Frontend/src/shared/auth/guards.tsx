import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { PageLoader } from '../ui/Spinner';
import { ForbiddenPage } from '../../app/ErrorPages';
import { useAuth } from './AuthProvider';
import type { Role } from './session';

// Охрана маршрутов — только для UX. Права всегда проверяет API.
export function RequireAuth({ children, roles }: { children: ReactNode; roles?: Role[] }) {
  const { status, hasRole } = useAuth();
  const location = useLocation();

  if (status === 'loading') return <PageLoader />;
  if (status === 'anonymous') {
    const returnUrl = location.pathname + location.search;
    return <Navigate to={`/login?returnUrl=${encodeURIComponent(returnUrl)}`} replace />;
  }
  if (roles && !hasRole(...roles)) return <ForbiddenPage />;
  return <>{children}</>;
}

// Страницы входа/регистрации для уже вошедшего пользователя не нужны
export function GuestOnly({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  if (status === 'loading') return <PageLoader />;
  if (status === 'authenticated') return <Navigate to="/" replace />;
  return <>{children}</>;
}
