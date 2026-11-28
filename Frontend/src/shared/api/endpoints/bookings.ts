import { http } from '../http';
import type {
  BookingFilter,
  ConfirmPaymentDTOs,
  CreateBookingDTOs,
  CreatePaymentDTOs,
  GetBookingDTOs,
  GetPaymentDTOs,
  PaymentFilter,
} from '../generated';
import type { PageParams, QueryParams } from '../types';

const id = (value: string) => encodeURIComponent(value);

export const bookingsApi = {
  create: (dto: CreateBookingDTOs) => http.post<GetBookingDTOs>('/api/bookings', dto),
  get: (bookingId: string) => http.get<GetBookingDTOs>(`/api/bookings/${id(bookingId)}`),
  mine: (page: PageParams) => http.page<GetBookingDTOs>('/api/bookings/my', { query: { ...page } }),
  upcoming: (page: PageParams) => http.page<GetBookingDTOs>('/api/bookings/my/upcoming', { query: { ...page } }),
  past: (page: PageParams) => http.page<GetBookingDTOs>('/api/bookings/my/past', { query: { ...page } }),
  cancel: (bookingId: string, reason?: string) =>
    http.put<boolean>(`/api/bookings/${id(bookingId)}/cancel`, { reason: reason || null }),
  // владелец: календарь бронирований стадиона
  forStadium: (stadiumId: string, filter: BookingFilter) =>
    http.page<GetBookingDTOs>(`/api/stadiums/${id(stadiumId)}/bookings`, { query: filter as QueryParams }),
  confirm: (bookingId: string) => http.put<boolean>(`/api/bookings/${id(bookingId)}/confirm`),
  // админ
  all: (filter: BookingFilter) => http.page<GetBookingDTOs>('/api/bookings', { query: filter as QueryParams }),
};

export const paymentsApi = {
  create: (dto: CreatePaymentDTOs) => http.post<GetPaymentDTOs>('/api/payments/create', dto),
  confirm: (dto: ConfirmPaymentDTOs) => http.post<GetPaymentDTOs>('/api/payments/confirm', dto),
  get: (paymentId: string) => http.get<GetPaymentDTOs>(`/api/payments/${id(paymentId)}`),
  forBooking: (bookingId: string) => http.get<GetPaymentDTOs[]>(`/api/payments/booking/${id(bookingId)}`),
  mine: (page: PageParams) => http.page<GetPaymentDTOs>('/api/payments/my', { query: { ...page } }),
  // админ
  all: (filter: PaymentFilter) => http.page<GetPaymentDTOs>('/api/payments', { query: filter as QueryParams }),
  refund: (paymentId: string) => http.put<boolean>(`/api/payments/${id(paymentId)}/refund`),
};
