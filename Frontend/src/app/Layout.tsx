import { useEffect } from 'react';
import { Link, Outlet, useLocation } from 'react-router';
import { useI18n } from '@/shared/i18n/I18nProvider';
import { themeFromLocation } from '@/shared/theme/useRouteTheme';
import { useTheme } from '@/shared/theme/ThemeProvider';
import { Header } from './shell/Header';
import { PhoneTabBar } from './shell/PhoneTabBar';
import { Ticker } from './shell/Ticker';

/** Корневой маршрут: синхронизирует тему URL → cookie/<html> и скроллит вверх при переходах. */
export function RootRoute() {
  const location = useLocation();
  const { theme, setTheme } = useTheme();

  useEffect(() => {
    const routeTheme = themeFromLocation(location.pathname, location.search);
    if (routeTheme && routeTheme !== theme) {
      setTheme(routeTheme, true);
    }
  }, [location.pathname, location.search, theme, setTheme]);

  useEffect(() => {
    window.scrollTo({ top: 0 });
  }, [location.pathname]);

  return <Outlet />;
}

function Footer() {
  const { t } = useI18n();
  return (
    <footer className="mt-16 border-t border-rule-soft bg-surface pb-20 sm:pb-0">
      <div className="sh-container flex flex-col gap-3 py-8 text-sm text-muted sm:flex-row sm:items-center sm:justify-between">
        <p>© {new Date().getFullYear()} StadiumHub — {t('footer.rights')}</p>
        <div className="flex flex-wrap gap-5">
          <Link to="/?choose=1" className="hover:text-ink">
            {t('nav.changeUniverse')}
          </Link>
          <Link to="/meetings" className="hover:text-ink">
            {t('nav.sport.play')}
          </Link>
          <Link to="/rankings" className="hover:text-ink">
            {t('nav.sport.rank')}
          </Link>
        </div>
      </div>
    </footer>
  );
}

export function Layout() {
  return (
    <div className="flex min-h-screen flex-col">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-4 focus:z-50 focus:rounded-lg focus:bg-surface focus:px-4 focus:py-2"
      >
        Перейти к содержимому
      </a>
      <Header />
      <Ticker />
      <main id="main" className="flex-1">
        <Outlet />
      </main>
      <Footer />
      <PhoneTabBar />
    </div>
  );
}
