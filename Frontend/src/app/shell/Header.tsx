import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, NavLink, useLocation, useNavigate } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import {
  Bell,
  CalendarCheck,
  ChevronDown,
  CreditCard,
  Heart,
  LayoutDashboard,
  Gamepad2,
  LogOut,
  Menu,
  MessageSquareWarning,
  Moon,
  Search,
  Shield,
  Star,
  Sun,
  Trophy,
  User,
  Users,
  X,
} from 'lucide-react';
import { notificationsApi } from '@/shared/api';
import { queryKeys } from '@/shared/api/queryKeys';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useI18n } from '@/shared/i18n/I18nProvider';
import { cn } from '@/shared/lib/cn';
import {
  DEFAULT_THEME,
  prefersReducedMotion,
  slugOf,
  surfaceOf,
  THEME_SLUGS,
  themePath,
  themeFromRoute,
  universeOf,
  type Theme,
  type Universe,
} from '@/shared/theme/theme';
import { useRouteTheme, useUniverseSubpath } from '@/shared/theme/useRouteTheme';
import { useTheme } from '@/shared/theme/ThemeProvider';
import { Avatar } from '@/shared/ui/Avatar';
import { ButtonLink } from '@/shared/ui/Button';
import { FIND_SUB, NAV_SLOTS, slotPath, slotQuery } from './nav';
import { tr } from '@/shared/i18n/tr';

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

const menuPanel = 'card absolute z-40 mt-2 w-64 border border-rule p-1.5 animate-fade-in';
const menuItem = 'flex min-h-11 items-center gap-2 rounded-lg px-3 text-sm text-ink-2 hover:bg-surface-2';

// ---------- Логотип (макет: квадрат цвета подтемы + «Stadium<Hub>») ----------
export function LogoMark({ universe, size = 34 }: { universe: Universe; size?: number }) {
  return universe === 'sport' ? (
    <svg width={size} height={size} viewBox="0 0 34 34" aria-hidden focusable="false">
      <rect width="34" height="34" rx="10" fill="var(--primary)" />
      <path d="M8 22c3-7 15-7 18 0" stroke="var(--on-primary)" strokeWidth="2.6" fill="none" strokeLinecap="round" />
      <circle cx="17" cy="13" r="3.4" fill="var(--on-primary)" />
    </svg>
  ) : (
    <svg width={size} height={size} viewBox="0 0 34 34" aria-hidden focusable="false">
      <path d="M8 0h26v26l-8 8H0V8z" fill="var(--primary)" />
      <path d="M8 22c3-7 15-7 18 0" stroke="var(--on-primary)" strokeWidth="2.6" fill="none" strokeLinecap="square" />
      <rect x="13.6" y="9.6" width="6.8" height="6.8" fill="var(--on-primary)" />
    </svg>
  );
}

export function Logo({ theme }: { theme: Theme }) {
  const universe = universeOf(theme);
  return (
    <Link to={themePath(theme)} className="flex min-h-11 shrink-0 items-center gap-2.5 text-ink" aria-label="StadiumHub">
      <LogoMark universe={universe} />
      <span className="logo-word">
        {universe === 'sport' ? (
          <>
            Stadium<span className="text-primary">Hub</span>
          </>
        ) : (
          'StadiumHub'
        )}
      </span>
    </Link>
  );
}

// ---------- Переход в другую вселенную (макет: контурная таблетка «Киберспорт») ----------
export function UniverseSwitch({ theme }: { theme: Theme }) {
  const { t } = useI18n();
  const universe = universeOf(theme);
  const other: Universe = universe === 'sport' ? 'esports' : 'sport';
  const animate = !prefersReducedMotion();
  return (
    <Link
      to={themePath(DEFAULT_THEME[other])}
      viewTransition={animate}
      className="universe-switch min-h-11 items-center gap-2 px-3.5 text-[13px] font-semibold text-ink-2 hover:text-ink"
    >
      {other === 'esports' && <Gamepad2 className="size-4" aria-hidden />}
      {t(other === 'sport' ? 'universe.sport' : 'universe.esports')}
    </Link>
  );
}

// ---------- Вкладки подтемы (вторая строка шапки) ----------
export function ThemeTabs({ theme, className }: { theme: Theme; className?: string }) {
  const { t } = useI18n();
  const universe = universeOf(theme);
  const sub = useUniverseSubpath();
  const currentSlug = slugOf(theme);
  return (
    <nav className={cn('theme-tabs', className)} aria-label={t(universe === 'sport' ? 'theme.label' : 'theme.labelEsports')}>
      {THEME_SLUGS[universe].map((slug) => {
        const target = themeFromRoute(universe, slug, surfaceOf(theme)) ?? DEFAULT_THEME[universe];
        return (
          <Link key={slug} to={themePath(target, sub, slotQuery(target, sub))} data-tab={slug} aria-selected={slug === currentSlug} aria-current={slug === currentSlug ? 'page' : undefined}>
            <span className="tab-dot" aria-hidden />
            {t(`theme.${slug}`)}
          </Link>
        );
      })}
    </nav>
  );
}

export function LangSwitch({ className }: { className?: string }) {
  const { lang, setLang, t } = useI18n();
  return (
    <div role="group" aria-label={t('header.lang')} className={cn('seg', className)}>
      {(['ru', 'tg'] as const).map((l) => (
        <button key={l} type="button" aria-pressed={lang === l} onClick={() => setLang(l)}>
          {l === 'ru' ? 'RU' : 'TJ'}
        </button>
      ))}
    </div>
  );
}

/** Светлая/тёмная тема — работает в обеих вселенных (Спорт и Киберспорт). */
export function ModeToggle({ className }: { className?: string }) {
  const { t } = useI18n();
  const { mode, toggleMode } = useTheme();
  return (
    <button type="button" onClick={toggleMode} aria-label={t('header.mode')} aria-pressed={mode === 'light'} className={cn('icon-btn', className)}>
      {mode === 'dark' ? <Sun className="size-[18px]" aria-hidden /> : <Moon className="size-[18px]" aria-hidden />}
    </button>
  );
}

function HeaderSearch({ theme }: { theme: Theme }) {
  const { t } = useI18n();
  const [open, setOpen] = useState(false);
  const [q, setQ] = useState('');
  const ref = useRef<HTMLDivElement>(null);
  const navigate = useNavigate();
  const universe = universeOf(theme);
  useClickOutside(ref, () => setOpen(false), open);

  const submit = (e: FormEvent) => {
    e.preventDefault();
    setOpen(false);
    navigate(slotPath(theme, FIND_SUB[universe], q.trim() ? { search: q.trim() } : undefined));
  };

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-label={t('header.search')}
        className="icon-btn"
      >
        <Search className="size-5" aria-hidden />
      </button>
      {open && (
        <form onSubmit={submit} role="search" className={cn(menuPanel, 'right-0 w-[min(calc(100vw-2rem),20rem)] p-2')}>
          <input
            autoFocus
            type="search"
            className="control"
            aria-label={t('header.search')}
            placeholder={t(universe === 'sport' ? 'header.searchPlaceholderSport' : 'header.searchPlaceholderEsports')}
            value={q}
            onChange={(e) => setQ(e.target.value)}
          />
        </form>
      )}
    </div>
  );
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
      className="relative flex size-11 items-center justify-center rounded-full text-ink hover:bg-surface-2"
      aria-label={count > 0 ? tr('Уведомления: {0} непрочитанных', count) : tr('Уведомления')}
    >
      <Bell className="size-5" aria-hidden />
      {count > 0 && (
        <span className="mono absolute right-1 top-1 flex min-w-4 items-center justify-center rounded-full bg-live px-1 text-[10px] leading-4 text-surface [[data-universe=esports]_&]:[background:var(--live-bg)] [[data-universe=esports]_&]:[color:var(--live-fg)]">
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
    { to: '/me/bookings', label: tr('Мои бронирования'), icon: CalendarCheck },
    { to: '/me/meetings', label: tr('Мои встречи'), icon: Users },
    { to: '/me/favorites', label: tr('Избранное'), icon: Heart },
    { to: '/me/payments', label: tr('Платежи'), icon: CreditCard },
    { to: '/me/reviews', label: tr('Мои отзывы'), icon: Star },
    { to: '/me/reports', label: tr('Мои жалобы'), icon: MessageSquareWarning },
    { to: `/players/${user?.id ?? ''}`, label: tr('Профиль игрока'), icon: Trophy },
    { to: '/me/profile', label: tr('Настройки профиля'), icon: User },
  ];

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => setOpen((v) => !v)}
        aria-expanded={open}
        aria-haspopup="menu"
        className="flex min-h-11 items-center gap-2 rounded-full p-1 pr-2 hover:bg-surface-2"
      >
        <Avatar name={profile?.fullName} url={profile?.avatarUrl} size="sm" />
        <span className="hidden max-w-32 truncate text-sm font-semibold text-ink-2 xl:block">{profile?.fullName ?? '…'}</span>
        <ChevronDown className="size-4 text-muted" aria-hidden />
      </button>
      {open && (
        <div role="menu" className={cn(menuPanel, 'right-0')}>
          <div className="border-b border-rule-soft px-3 py-2">
            <p className="truncate text-sm font-bold text-ink">{profile?.fullName}</p>
            <p className="truncate text-xs text-muted">{profile?.email}</p>
          </div>
          {hasRole('Manager') && (
            <MenuLink to="/owner" icon={LayoutDashboard} onSelect={() => setOpen(false)}>
              {tr('Панель владельца')}
            </MenuLink>
          )}
          {hasRole('Admin') && (
            <MenuLink to="/admin" icon={Shield} onSelect={() => setOpen(false)}>
              {tr('Админ-панель')}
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
            className={cn(menuItem, 'mt-1 w-full border-t border-rule-soft text-left text-danger hover:bg-danger-bg')}
          >
            <LogOut className="size-4" aria-hidden />
            {tr('Выйти')}
          </button>
        </div>
      )}
    </div>
  );
}

function MenuLink({ to, icon: Icon, children, onSelect }: { to: string; icon: typeof User; children: React.ReactNode; onSelect: () => void }) {
  return (
    <Link role="menuitem" to={to} onClick={onSelect} className={menuItem}>
      <Icon className="size-4 text-muted" aria-hidden />
      {children}
    </Link>
  );
}

function AuthArea({ compact }: { compact?: boolean }) {
  const { status } = useAuth();
  const { t } = useI18n();
  const location = useLocation();
  if (status === 'authenticated')
    return (
      <>
        <NotificationBell />
        <UserMenu />
      </>
    );
  if (status !== 'anonymous') return null;
  return (
    <>
      <ButtonLink to={`/login?returnUrl=${encodeURIComponent(location.pathname + location.search)}`} variant="ghost" size="sm">
        {t('header.login')}
      </ButtonLink>
      {!compact && (
        <ButtonLink to="/register" variant="primary" size="sm" className="hidden xl:inline-flex">
          {t('header.register')}
        </ButtonLink>
      )}
    </>
  );
}

/** Разделы вселенной (слоты DS 1.5) — в строке шапки на десктопе, списком в мобильном меню */
export function SectionNav({ theme, vertical }: { theme: Theme; vertical?: boolean }) {
  const { t } = useI18n();
  const universe = universeOf(theme);
  return (
    <nav aria-label={t('nav.main')} className={cn('header-nav', vertical ? 'flex flex-col' : 'flex min-w-0 gap-0.5 overflow-x-auto')}>
      {NAV_SLOTS[universe].map((slot) => (
        <NavLink key={slot.sub} to={slotPath(theme, slot.sub)} end>
          {t(slot.label)}
        </NavLink>
      ))}
    </nav>
  );
}

// ---------- Шапка: [Лого] [Разделы] ..... [Вселенная] [Поиск] [☀] [RU|TJ] [Войти/Аватар] / [вкладки подтемы] ----------
export function Header() {
  const theme = useRouteTheme();
  const { t } = useI18n();
  const [mobileOpen, setMobileOpen] = useState(false);
  const location = useLocation();
  useEffect(() => {
    setMobileOpen(false);
  }, [location.pathname]);

  return (
    <header className="site-header sticky top-0 z-[var(--z-header)]">
      <div className="sh-container flex min-h-[var(--header-h)] items-center gap-3 py-2.5 xl:gap-6">
        <Logo theme={theme} />
        <div className="hidden min-w-0 flex-1 lg:block">
          <SectionNav theme={theme} />
        </div>
        <div className="ml-auto flex items-center gap-2">
          <div className="hidden lg:flex">
            <UniverseSwitch theme={theme} />
          </div>
          <HeaderSearch theme={theme} />
          <ModeToggle />
          <LangSwitch className="hidden lg:inline-flex" />
          <div className="hidden items-center gap-1 sm:flex">
            <AuthArea />
          </div>
          <button
            type="button"
            className="icon-btn lg:hidden"
            onClick={() => setMobileOpen((v) => !v)}
            aria-label={t('nav.menu')}
            aria-expanded={mobileOpen}
          >
            {mobileOpen ? <X className="size-5" /> : <Menu className="size-5" />}
          </button>
        </div>
      </div>
      <div className="header-sub">
        <ThemeTabs theme={theme} className="sh-container" />
      </div>
      {mobileOpen && (
        <div role="dialog" aria-modal="true" aria-label={t('nav.menu')} className="mobile-drawer lg:hidden">
          <div className="flex min-h-12 items-center justify-between">
            <Logo theme={theme} />
            <button
              type="button"
              className="icon-btn"
              onClick={() => setMobileOpen(false)}
              aria-label={tr('Закрыть')}
            >
              <X className="size-5" />
            </button>
          </div>
          <nav aria-label={t('nav.main')} className="mobile-drawer-nav">
            {NAV_SLOTS[universeOf(theme)].map((slot) => (
              <NavLink
                key={slot.sub}
                to={slotPath(theme, slot.sub)}
                end
                onClick={() => setMobileOpen(false)}
                className="mobile-drawer-link"
              >
                <span>{t(slot.label)}</span>
                <span aria-hidden className="text-muted">→</span>
              </NavLink>
            ))}
          </nav>
          <div className="flex flex-wrap items-center justify-between gap-3 py-2">
            <UniverseSwitch theme={theme} />
            <LangSwitch />
          </div>
          <div className="mt-auto flex flex-col gap-2.5 pt-4">
            <AuthArea compact />
          </div>
        </div>
      )}
    </header>
  );
}
