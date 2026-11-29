import { NavLink } from 'react-router';
import { CalendarCheck, Flame, Gamepad2, MapPin, Monitor, Trophy, User, Users } from 'lucide-react';
import { useAuth } from '@/shared/auth/AuthProvider';
import { useI18n } from '@/shared/i18n/I18nProvider';
import { slotPath } from './nav';
import { useRouteTheme } from '@/shared/theme/useRouteTheme';
import { universeOf } from '@/shared/theme/theme';
import { tr } from '@/shared/i18n/tr';

interface TabItem {
  to: string;
  label: string;
  icon: typeof Users;
  end?: boolean;
}

/** Нижняя панель навигации на телефонах (< 640px) — 5 табов по макету StadiumHub. */
export function PhoneTabBar() {
  const theme = useRouteTheme();
  const universe = universeOf(theme);
  const { status } = useAuth();
  const { t } = useI18n();

  const profileTo = status === 'authenticated' ? '/me/profile' : '/login';

  const tabs: TabItem[] =
    universe === 'sport'
      ? [
          { to: slotPath(theme, '/meetings'), label: t('nav.sport.play'), icon: Users },
          { to: slotPath(theme, '/venues'), label: tr('Бронь'), icon: MapPin },
          { to: '/map', label: tr('Карта'), icon: Flame },
          { to: '/me/bookings', label: tr('Мои'), icon: CalendarCheck },
          { to: profileTo, label: tr('Профиль'), icon: User },
        ]
      : [
          { to: slotPath(theme, '/meetings'), label: t('nav.esports.play'), icon: Gamepad2 },
          { to: slotPath(theme, '/clubs'), label: t('nav.esports.find'), icon: Monitor },
          { to: slotPath(theme, '/tournaments'), label: t('nav.esports.compete'), icon: Trophy },
          { to: slotPath(theme, '/rankings'), label: t('nav.esports.rank'), icon: Flame },
          { to: profileTo, label: tr('Профиль'), icon: User },
        ];

  return (
    <nav aria-label={t('nav.main')} className="phone-tabbar sm:hidden">
      {tabs.map((tab) => {
        const Icon = tab.icon;
        return (
          <NavLink key={tab.to} to={tab.to} end={tab.end} className="phone-tab">
            <Icon className="size-[21px]" aria-hidden />
            <span>{tab.label}</span>
          </NavLink>
        );
      })}
    </nav>
  );
}
