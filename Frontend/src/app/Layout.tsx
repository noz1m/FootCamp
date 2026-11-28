import { useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import {
  Bell,
  CalendarCheck,
  ChevronDown,
  CreditCard,
  Gamepad2,
  Heart,
  LayoutDashboard,
  LogOut,
  Menu,
  MessageSquareWarning,
  Shield,
  Star,
  Trophy,
  User,
  Users,
  X,
} from 'lucide-react';
import { notificationsApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { cn } from '@/shared/lib/cn';
import { Avatar } from '@/shared/ui/Avatar';
import { ButtonLink } from '@/shared/ui/Button';
import { Container } from '@/shared/ui/Page';

const mainNav = [
  { to: '/', label: 'Площадки', end: true },
  { to: '/clubs', label: 'Компьютерные клубы' },
  { to: '/meetings', label: 'Встречи' },
  { to: '/rankings', label: 'Рейтинг' },
];

function useClickOutside(ref: React.RefObject<HTMLElement | null>, onOutside: () => void, active: boolean) {
  useEffect(() => {
    if (!active) return;
    const onPointer = (e: PointerEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) onOutside();
    };
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onOutside();
    document.addEventListener('pointerdown', onPointer);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('pointerdown', onPointer);
      document.removeEventListener('keydown', onKey);
    };
  }, [ref, onOutside, active]);
}

function NotificationBell() {
  const { data: count = 0 } = useQuery({
    queryKey: queryKeys.unreadCount,
    queryFn: notificationsApi.unreadCount,
    refetchInterval: 60_000,
    refetchIntervalInBackground: false, // фоновые вкладки не опрашивают сервер
    refetchOnWindowFocus: true,
  });
  return (
    <Link
      to="/me/notifications"
      className="relative rounded-lg p-2 text-ink-700 hover:bg-ink-100"
      aria-label={count > 0 ? `Уведомления: ${count} непрочитанных` : 'Уведомления'}
    >
      <Bell className="size-5" />
      {count > 0 && (
        <span className="absolute right-1 top-1 flex min-w-4 items-center justify-center rounded-full bg-red-600 px-1 text-[10px] font-semibold leading-4 text-white">
          {count > 99 ? '99+' : count}
        </span>
      )}
    </Link>
  );
}

function UserMenu() {
  const { profile, user, hasRole, logout } = useAuth();
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  const navigate = useNavigate();
  useClickOutside(ref, () => setOpen(false), open);

  const items = [
    { to: '/me/bookings', label: 'Мои бронирования', icon: CalendarCheck },
    { to: '/me/meetings', label: 'Мои встречи', icon: Users },
    { to: '/me/favorites', label: 'Избранное', icon: Heart },
    { to: '/me/payments', label: 'Платежи', icon: CreditCard },
    { to: '/me/reviews', label: 'Мои отзывы', icon: Star },
    { to: '/me/reports', label: 'Мои жалобы', icon: MessageSquareWarning },
    { to: `/players/${user?.id ?? ''}`, label: 'Профиль игрока', icon: Trophy },
    { to: '/me/profile', label: 'Настройки профиля', icon: User },
  ];

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-haspopup="menu"
        className="flex items-center gap-2 rounded-lg p-1 pr-2 hover:bg-ink-100"
      >
        <Avatar name={profile?.fullName} url={profile?.avatarUrl} size="sm" />
        <span className="hidden max-w-32 truncate text-sm font-medium text-ink-700 lg:block">{profile?.fullName ?? '…'}</span>
        <ChevronDown className="size-4 text-ink-500" aria-hidden />
      </button>
      {open && (
        <div role="menu" className="absolute right-0 z-40 mt-2 w-64 rounded-xl border border-ink-100 bg-white p-1.5 shadow-pop animate-fade-in">
          <div className="border-b border-ink-100 px-3 py-2">
            <p className="truncate text-sm font-medium text-ink-900">{profile?.fullName}</p>
            <p className="truncate text-xs text-ink-500">{profile?.email}</p>
          </div>
          {hasRole('Manager') && (
            <MenuLink to="/owner" icon={LayoutDashboard} onSelect={() => setOpen(false)}>
              Панель владельца
            </MenuLink>
          )}
          {hasRole('Admin') && (
            <MenuLink to="/admin" icon={Shield} onSelect={() => setOpen(false)}>
              Админ-панель
            </MenuLink>
          )}
          {items.map((item) => (
            <MenuLink key={item.to} to={item.to} icon={item.icon} onSelect={() => setOpen(false)}>
              {item.label}
            </MenuLink>
          ))}
          <button
            type="button"
            role="menuitem"
            onClick={async () => {
              setOpen(false);
              await logout();
              navigate('/', { replace: true });
            }}
            className="mt-1 flex w-full items-center gap-2 rounded-lg border-t border-ink-100 px-3 py-2 text-left text-sm text-red-600 hover:bg-red-50"
          >
            <LogOut className="size-4" aria-hidden />
            Выйти
          </button>
        </div>
      )}
    </div>
  );
}

function MenuLink({ to, icon: Icon, children, onSelect }: { to: string; icon: typeof User; children: React.ReactNode; onSelect: () => void }) {
  return (
    <Link role="menuitem" to={to} onClick={onSelect} className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-ink-700 hover:bg-ink-50">
      <Icon className="size-4 text-ink-500" aria-hidden />
      {children}
    </Link>
  );
}

function Header() {
  const { status } = useAuth();
  const [mobileOpen, setMobileOpen] = useState(false);
  const location = useLocation();
  useEffect(() => {
    setMobileOpen(false);
  }, [location.pathname]);

  const navLink = ({ isActive }: { isActive: boolean }) =>
    cn('rounded-lg px-3 py-2 text-sm font-medium transition-colors', isActive ? 'bg-brand-50 text-brand-700' : 'text-ink-700 hover:bg-ink-100');

  return (
    <header className="sticky top-0 z-30 border-b border-ink-100 bg-white/90 backdrop-blur">
      <Container className="flex h-16 items-center gap-4">
        <button type="button" className="rounded-lg p-2 md:hidden" onClick={() => setMobileOpen((v) => !v)} aria-label="Меню" aria-expanded={mobileOpen}>
          {mobileOpen ? <X className="size-5" /> : <Menu className="size-5" />}
        </button>
        <Link to="/" className="flex items-center gap-2 font-bold text-ink-900">
          <span className="flex size-8 items-center justify-center rounded-lg bg-brand-600 text-white">
            <Gamepad2 className="size-5" aria-hidden />
          </span>
          StadiumHub
        </Link>
        <nav aria-label="Основная навигация" className="hidden items-center gap-1 md:flex">
          {mainNav.map((item) => (
            <NavLink key={item.to} to={item.to} end={item.end} className={navLink}>
              {item.label}
            </NavLink>
          ))}
        </nav>
        <div className="ml-auto flex items-center gap-1">
          {status === 'authenticated' ? (
            <>
              <NotificationBell />
              <UserMenu />
            </>
          ) : status === 'anonymous' ? (
            <>
              <ButtonLink to={`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`} variant="ghost" size="sm">
                Войти
              </ButtonLink>
              <ButtonLink to="/register" size="sm">
                Регистрация
              </ButtonLink>
            </>
          ) : null}
        </div>
      </Container>
      {mobileOpen && (
        <nav aria-label="Мобильная навигация" className="border-t border-ink-100 bg-white md:hidden">
          <Container className="flex flex-col gap-1 py-3">
            {mainNav.map((item) => (
              <NavLink key={item.to} to={item.to} end={item.end} className={navLink}>
                {item.label}
              </NavLink>
            ))}
          </Container>
        </nav>
      )}
    </header>
  );
}

function Footer() {
  return (
    <footer className="mt-16 border-t border-ink-100 bg-white">
      <Container className="flex flex-col gap-2 py-8 text-sm text-ink-500 sm:flex-row sm:justify-between">
        <p>© {new Date().getFullYear()} StadiumHub — бронирование спортивных площадок и компьютерных клубов</p>
        <div className="flex gap-4">
          <Link to="/meetings" className="hover:text-ink-900">
            Встречи
          </Link>
          <Link to="/rankings" className="hover:text-ink-900">
            Рейтинг игроков
          </Link>
        </div>
      </Container>
    </footer>
  );
}

export function Layout() {
  const location = useLocation();
  // при переходе между страницами — наверх (кроме смены только query-параметров)
  useEffect(() => {
    window.scrollTo({ top: 0 });
  }, [location.pathname]);

  return (
    <div className="flex min-h-screen flex-col">
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-4 focus:z-50 focus:rounded-lg focus:bg-white focus:px-4 focus:py-2 focus:shadow-pop">
        Перейти к содержимому
      </a>
      <Header />
      <main id="main" className="flex-1">
        <Outlet />
      </main>
      <Footer />
    </div>
  );
}
