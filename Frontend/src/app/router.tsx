/* eslint-disable react-refresh/only-export-components */
import { Fragment, lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter, Navigate, useLocation, useParams, useSearchParams } from 'react-router';
import { GuestOnly, RequireAuth } from '@/shared/auth/guards';
import { PageLoader } from '@/shared/ui';
import { NotFoundPage } from './ErrorPages';
import { Layout, RootRoute } from './Layout';
import { DEFAULT_THEME, themeFromRoute, type Universe } from '@/shared/theme/theme';
import { useTheme } from '@/shared/theme/ThemeProvider';
import { slotPath } from './shell/nav';

const GatePage = lazy(() => import('@/features/home/GatePage').then((m) => ({ default: m.GatePage })));
const MapPage = lazy(() => import('@/features/map/MapPage').then((m) => ({ default: m.MapPage })));
const HomePage = lazy(() => import('@/features/home/HomePage').then((m) => ({ default: m.HomePage })));
const StadiumsCatalogPage = lazy(() => import('@/features/stadiums/StadiumsCatalogPage').then((m) => ({ default: m.StadiumsCatalogPage })));
const StadiumDetailPage = lazy(() => import('@/features/stadiums/StadiumDetailPage').then((m) => ({ default: m.StadiumDetailPage })));
const ClubsCatalogPage = lazy(() => import('@/features/clubs/ClubsCatalogPage').then((m) => ({ default: m.ClubsCatalogPage })));
const ClubDetailPage = lazy(() => import('@/features/clubs/ClubDetailPage').then((m) => ({ default: m.ClubDetailPage })));
const MeetingsListPage = lazy(() => import('@/features/meetings/MeetingsListPage').then((m) => ({ default: m.MeetingsListPage })));
const MeetingDetailPage = lazy(() => import('@/features/meetings/MeetingDetailPage').then((m) => ({ default: m.MeetingDetailPage })));
const RankingsPage = lazy(() => import('@/features/rankings/RankingsPage').then((m) => ({ default: m.RankingsPage })));
const PlayerProfilePage = lazy(() => import('@/features/rankings/PlayerProfilePage').then((m) => ({ default: m.PlayerProfilePage })));

const LoginPage = lazy(() => import('@/features/auth/AuthPages').then((m) => ({ default: m.LoginPage })));
const RegisterPage = lazy(() => import('@/features/auth/AuthPages').then((m) => ({ default: m.RegisterPage })));
const ForgotPasswordPage = lazy(() => import('@/features/auth/AuthPages').then((m) => ({ default: m.ForgotPasswordPage })));
const ResetPasswordPage = lazy(() => import('@/features/auth/AuthPages').then((m) => ({ default: m.ResetPasswordPage })));
const ConfirmEmailPage = lazy(() => import('@/features/auth/AuthPages').then((m) => ({ default: m.ConfirmEmailPage })));

const ProfilePage = lazy(() => import('@/features/account/ProfilePage').then((m) => ({ default: m.ProfilePage })));
const MyBookingsPage = lazy(() => import('@/features/account/MyBookingsPage').then((m) => ({ default: m.MyBookingsPage })));
const MyPaymentsPage = lazy(() => import('@/features/account/AccountPages').then((m) => ({ default: m.MyPaymentsPage })));
const MyFavoritesPage = lazy(() => import('@/features/account/AccountPages').then((m) => ({ default: m.MyFavoritesPage })));
const MyMeetingsPage = lazy(() => import('@/features/account/AccountPages').then((m) => ({ default: m.MyMeetingsPage })));
const MyReviewsPage = lazy(() => import('@/features/account/AccountPages').then((m) => ({ default: m.MyReviewsPage })));
const NotificationsPage = lazy(() => import('@/features/account/AccountPages').then((m) => ({ default: m.NotificationsPage })));
const MyReportsPage = lazy(() => import('@/features/account/AccountPages').then((m) => ({ default: m.MyReportsPage })));

const OwnerDashboardPage = lazy(() => import('@/features/owner/OwnerDashboardPage').then((m) => ({ default: m.OwnerDashboardPage })));
const CreateStadiumPage = lazy(() => import('@/features/owner/CreateVenuePages').then((m) => ({ default: m.CreateStadiumPage })));
const CreateClubPage = lazy(() => import('@/features/owner/CreateVenuePages').then((m) => ({ default: m.CreateClubPage })));
const OwnerVenueManagePage = lazy(() => import('@/features/owner/OwnerVenueManagePage').then((m) => ({ default: m.OwnerVenueManagePage })));

const AdminDashboardPage = lazy(() => import('@/features/admin/AdminDashboardPage').then((m) => ({ default: m.AdminDashboardPage })));

const page = (element: ReactNode) => <Suspense fallback={<PageLoader />}>{element}</Suspense>;

/** /:universe/:theme — неизвестная подтема → 404; смена подтемы пересоздаёт страницу (сброс локальных фильтров) */
function UniversePage({ universe, children }: { universe: Universe; children: ReactNode }) {
  const { theme: slug } = useParams();
  const [params] = useSearchParams();
  const theme = themeFromRoute(universe, slug, params.get('surface'));
  if (!theme) return <NotFoundPage />;
  return <Fragment key={theme}>{page(children)}</Fragment>;
}

/** Старые плоские ссылки (/clubs, /meetings, /rankings) → раздел текущей вселенной, с сохранением query */
function LegacyRedirect({ sub, force }: { sub: Partial<Record<Universe, string>>; force?: Universe }) {
  const { theme, universe } = useTheme();
  const { search } = useLocation();
  const target = force ?? universe;
  const base = slotPath(target === universe ? theme : DEFAULT_THEME[target], sub[target] ?? '');
  const extra = search.replace(/^\?/, '');
  return <Navigate to={extra ? `${base}${base.includes('?') ? '&' : '?'}${extra}` : base} replace />;
}

const universeRoutes = (universe: Universe, sections: [string, ReactNode][]) => ({
  path: `${universe}/:theme`,
  children: [
    { index: true, element: <UniversePage universe={universe}><HomePage /></UniversePage> },
    ...sections.map(([path, element]) => ({ path, element: <UniversePage universe={universe}>{element}</UniversePage> })),
  ],
});

export const router = createBrowserRouter([
  {
    element: <RootRoute />,
    children: [
      // экран-развилка — без шапки
      { index: true, element: page(<GatePage />) },
      {
        path: '/',
        element: <Layout />,
        children: [
          universeRoutes('sport', [
            ['venues', <StadiumsCatalogPage />],
            ['map', <MapPage />],
            ['meetings', <MeetingsListPage />],
            ['leagues', <MeetingsListPage />],
            ['rankings', <RankingsPage />],
          ]),
          universeRoutes('esports', [
            ['clubs', <ClubsCatalogPage />],
            ['map', <MapPage />],
            ['lobbies', <MeetingsListPage />],
            ['tournaments', <MeetingsListPage />],
            ['rankings', <RankingsPage />],
          ]),

          { path: 'map', element: <LegacyRedirect sub={{ sport: '/map', esports: '/map' }} /> },
          { path: 'stadiums', element: <LegacyRedirect sub={{ sport: '/venues' }} force="sport" /> },
          { path: 'stadiums/:id', element: page(<StadiumDetailPage />) },
          { path: 'clubs', element: <LegacyRedirect sub={{ esports: '/clubs' }} force="esports" /> },
          { path: 'clubs/:id', element: page(<ClubDetailPage />) },
          { path: 'meetings', element: <LegacyRedirect sub={{ sport: '/meetings', esports: '/lobbies' }} /> },
          { path: 'meetings/:id', element: page(<MeetingDetailPage />) },
          { path: 'rankings', element: <LegacyRedirect sub={{ sport: '/rankings', esports: '/rankings' }} /> },
          { path: 'players/:userId', element: page(<PlayerProfilePage />) },

          { path: 'login', element: page(<GuestOnly><LoginPage /></GuestOnly>) },
          { path: 'register', element: page(<GuestOnly><RegisterPage /></GuestOnly>) },
          { path: 'forgot-password', element: page(<GuestOnly><ForgotPasswordPage /></GuestOnly>) },
          { path: 'reset-password', element: page(<GuestOnly><ResetPasswordPage /></GuestOnly>) },
          { path: 'confirm-email', element: page(<ConfirmEmailPage />) },

          { path: 'me/profile', element: page(<RequireAuth><ProfilePage /></RequireAuth>) },
          { path: 'me/bookings', element: page(<RequireAuth><MyBookingsPage /></RequireAuth>) },
          { path: 'me/payments', element: page(<RequireAuth><MyPaymentsPage /></RequireAuth>) },
          { path: 'me/favorites', element: page(<RequireAuth><MyFavoritesPage /></RequireAuth>) },
          { path: 'me/meetings', element: page(<RequireAuth><MyMeetingsPage /></RequireAuth>) },
          { path: 'me/reviews', element: page(<RequireAuth><MyReviewsPage /></RequireAuth>) },
          { path: 'me/notifications', element: page(<RequireAuth><NotificationsPage /></RequireAuth>) },
          { path: 'me/reports', element: page(<RequireAuth><MyReportsPage /></RequireAuth>) },

          { path: 'owner', element: page(<RequireAuth roles={['Manager', 'Admin']}><OwnerDashboardPage /></RequireAuth>) },
          { path: 'owner/stadiums/new', element: page(<RequireAuth roles={['Manager', 'Admin']}><CreateStadiumPage /></RequireAuth>) },
          { path: 'owner/clubs/new', element: page(<RequireAuth roles={['Manager', 'Admin']}><CreateClubPage /></RequireAuth>) },
          { path: 'owner/venues/:id', element: page(<RequireAuth roles={['Manager', 'Admin']}><OwnerVenueManagePage /></RequireAuth>) },

          { path: 'admin', element: page(<RequireAuth roles={['Admin']}><AdminDashboardPage /></RequireAuth>) },

          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]);
