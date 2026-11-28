import { http } from '../http';
import type {
  CreateMatchDTOs,
  CreateMeetingMessageDTOs,
  CreateReportDTOs,
  CreateReviewDTOs,
  GetFavoriteDTOs,
  GetMatchDTOs,
  GetMatchRequestDTOs,
  GetMeetingMessageDTOs,
  GetNotificationDTOs,
  GetReportDTOs,
  GetReviewDTOs,
  InviteToMatchDTOs,
  MatchFilter,
  NotificationFilter,
  NotificationSettingDTOs,
  OwnerResponseDTOs,
  ReportFilter,
  ResolveReportDTOs,
  ReviewFilter,
  SetParticipantRoleDTOs,
  SetStreamDTOs,
  UpdateMatchDTOs,
  UpdateReviewDTOs,
} from '../generated';
import type { PageParams, QueryParams } from '../types';

const id = (value: string) => encodeURIComponent(value);

export const meetingsApi = {
  list: (filter: MatchFilter) => http.page<GetMatchDTOs>('/api/meetings', { query: filter as QueryParams }),
  upcoming: (page: PageParams) => http.page<GetMatchDTOs>('/api/meetings/upcoming', { query: { ...page } }),
  mine: (page: PageParams) => http.page<GetMatchDTOs>('/api/meetings/my', { query: { ...page } }),
  forStadium: (stadiumId: string, page: PageParams) =>
    http.page<GetMatchDTOs>(`/api/meetings/stadium/${id(stadiumId)}`, { query: { ...page } }),
  get: (meetingId: string) => http.get<GetMatchDTOs>(`/api/meetings/${id(meetingId)}`),
  create: (dto: CreateMatchDTOs) => http.post<GetMatchDTOs>('/api/meetings', dto),
  update: (meetingId: string, dto: UpdateMatchDTOs) => http.put<GetMatchDTOs>(`/api/meetings/${id(meetingId)}`, dto),
  cancel: (meetingId: string) => http.put<boolean>(`/api/meetings/${id(meetingId)}/cancel`),
  invite: (meetingId: string, dto: InviteToMatchDTOs) =>
    http.post<GetMatchRequestDTOs>(`/api/meetings/${id(meetingId)}/invite`, dto),
  acceptInvitation: (invitationId: string) => http.put<boolean>(`/api/meetings/invitations/${id(invitationId)}/accept`),
  declineInvitation: (invitationId: string) => http.put<boolean>(`/api/meetings/invitations/${id(invitationId)}/decline`),
  setParticipantRole: (meetingId: string, participantId: string, dto: SetParticipantRoleDTOs) =>
    http.put<GetMatchRequestDTOs>(`/api/meetings/${id(meetingId)}/participants/${id(participantId)}`, dto),

  // заявки/приглашения текущего пользователя
  myRequests: (page: PageParams) => http.page<GetMatchRequestDTOs>('/api/match-requests/my', { query: { ...page } }),
  pendingRequests: (meetingId: string) => http.get<GetMatchRequestDTOs[]>(`/api/match-requests/match/${id(meetingId)}/pending`),
  approveRequest: (requestId: string) => http.put<boolean>(`/api/match-requests/${id(requestId)}/approve`),
  rejectRequest: (requestId: string) => http.put<boolean>(`/api/match-requests/${id(requestId)}/reject`),
  requestToJoin: (meetingId: string) => http.post<GetMatchRequestDTOs>('/api/match-requests', { matchId: meetingId }),

  // чат и трансляция
  messages: (meetingId: string, before?: string, take = 50) =>
    http.get<GetMeetingMessageDTOs[]>(`/api/meetings/${id(meetingId)}/messages`, { query: { before, take } }),
  sendMessage: (meetingId: string, dto: CreateMeetingMessageDTOs) =>
    http.post<GetMeetingMessageDTOs>(`/api/meetings/${id(meetingId)}/messages`, dto),
  deleteMessage: (meetingId: string, messageId: string) =>
    http.delete(`/api/meetings/${id(meetingId)}/messages/${id(messageId)}`),
  setStream: (meetingId: string, dto: SetStreamDTOs) => http.put<string | null>(`/api/meetings/${id(meetingId)}/stream`, dto),
  streamQr: (meetingId: string) => http.blob(`/api/meetings/${id(meetingId)}/stream/qr`),
};

export const reviewsApi = {
  forStadium: (stadiumId: string, filter: ReviewFilter) =>
    http.page<GetReviewDTOs>(`/api/stadiums/${id(stadiumId)}/reviews`, { query: filter as QueryParams }),
  mine: (page: PageParams) => http.page<GetReviewDTOs>('/api/reviews/my', { query: { ...page } }),
  create: (dto: CreateReviewDTOs) => http.post<GetReviewDTOs>('/api/reviews', dto),
  update: (reviewId: string, dto: UpdateReviewDTOs) => http.put<GetReviewDTOs>(`/api/reviews/${id(reviewId)}`, dto),
  remove: (reviewId: string) => http.delete(`/api/reviews/${id(reviewId)}`),
  respond: (reviewId: string, dto: OwnerResponseDTOs) =>
    http.post<GetReviewDTOs>(`/api/reviews/${id(reviewId)}/owner-response`, dto),
  uploadPhotos: (reviewId: string, files: File[]) => {
    const form = new FormData();
    files.forEach((f) => form.append('files', f));
    return http.upload<GetReviewDTOs>(`/api/reviews/${id(reviewId)}/photos`, form);
  },
  all: (filter: ReviewFilter) => http.page<GetReviewDTOs>('/api/reviews', { query: filter as QueryParams }),
};

export const favoritesApi = {
  mine: (page: PageParams) => http.page<GetFavoriteDTOs>('/api/favorites/my', { query: { ...page } }),
  add: (stadiumId: string) => http.post<boolean>(`/api/stadiums/${id(stadiumId)}/favorite`),
  remove: (stadiumId: string) => http.delete(`/api/stadiums/${id(stadiumId)}/favorite`),
};

export const notificationsApi = {
  mine: (filter: NotificationFilter) => http.page<GetNotificationDTOs>('/api/notifications/my', { query: filter as QueryParams }),
  unreadCount: () => http.get<number>('/api/notifications/unread-count'),
  markRead: (notificationId: string) => http.put<boolean>(`/api/notifications/${id(notificationId)}/read`),
  markAllRead: () => http.put<boolean>('/api/notifications/read-all'),
  remove: (notificationId: string) => http.delete(`/api/notifications/${id(notificationId)}`),
  settings: () => http.get<NotificationSettingDTOs[]>('/api/notifications/settings'),
  updateSetting: (dto: NotificationSettingDTOs) => http.put<NotificationSettingDTOs>('/api/notifications/settings', dto),
};

export const reportsApi = {
  create: (dto: CreateReportDTOs) => http.post<GetReportDTOs>('/api/reports', dto),
  mine: (page: PageParams) => http.page<GetReportDTOs>('/api/reports/my', { query: { ...page } }),
  all: (filter: ReportFilter) => http.page<GetReportDTOs>('/api/reports', { query: filter as QueryParams }),
  resolve: (reportId: string, dto: ResolveReportDTOs) => http.put<GetReportDTOs>(`/api/reports/${id(reportId)}/resolve`, dto),
};
