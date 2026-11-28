/* eslint-disable react-refresh/only-export-components */
import { lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter } from 'react-router';
import { GuestOnly, RequireAuth } from '@/shared/auth/guards';
import { PageLoader } from '@/shared/ui';
import { NotFoundPage } from './ErrorPages';
import { Layout } from './Layout';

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

export const router = createBrowserRouter([
  {
    path: '/',
    element: <Layout />,
    children: [
      { index: true, element: page(<StadiumsCatalogPage />) },
      { path: 'stadiums/:id', element: page(<StadiumDetailPage />) },
      { path: 'clubs', element: page(<ClubsCatalogPage />) },
      { path: 'clubs/:id', element: page(<ClubDetailPage />) },
      { path: 'meetings', element: page(<MeetingsListPage />) },
      { path: 'meetings/:id', element: page(<MeetingDetailPage />) },
      { path: 'rankings', element: page(<RankingsPage />) },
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
]);
