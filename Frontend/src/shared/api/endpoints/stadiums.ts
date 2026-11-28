import { http } from '../http';
import type {
  AvailableSlotDTOs,
  CreateBlockedTimeDTOs,
  CreateStadiumAmenityDTOs,
  CreateStadiumDTOs,
  CreateStadiumScheduleDTOs,
  GetBlockedTimeDTOs,
  GetSportTypeDTOs,
  GetStadiumAmenityDTOs,
  GetStadiumDTOs,
  GetStadiumPhotoDTOs,
  GetStadiumScheduleDTOs,
  StadiumFilter,
  StadiumStatisticsDTOs,
  UpdateStadiumAmenityDTOs,
  UpdateStadiumDTOs,
} from '../generated';
import type { QueryParams } from '../types';

const id = (value: string) => encodeURIComponent(value);

export const stadiumsApi = {
  list: (filter: StadiumFilter) => http.page<GetStadiumDTOs>('/api/stadiums', { query: filter as QueryParams }),
  get: (stadiumId: string) => http.get<GetStadiumDTOs>(`/api/stadiums/${id(stadiumId)}`),
  mine: () => http.get<GetStadiumDTOs[]>('/api/stadiums/my'),
  create: (dto: CreateStadiumDTOs) => http.post<GetStadiumDTOs>('/api/stadiums', dto),
  update: (stadiumId: string, dto: UpdateStadiumDTOs) => http.put<GetStadiumDTOs>(`/api/stadiums/${id(stadiumId)}`, dto),
  remove: (stadiumId: string) => http.delete(`/api/stadiums/${id(stadiumId)}`),
  deactivate: (stadiumId: string) => http.put<boolean>(`/api/stadiums/${id(stadiumId)}/deactivate`),
  activate: (stadiumId: string) => http.put<boolean>(`/api/stadiums/${id(stadiumId)}/activate`),

  availableSlots: (stadiumId: string, date: string, slotMinutes = 60) =>
    http.get<AvailableSlotDTOs[]>(`/api/stadiums/${id(stadiumId)}/available-slots`, { query: { date, slotMinutes } }),

  schedules: (stadiumId: string) => http.get<GetStadiumScheduleDTOs[]>(`/api/stadiums/${id(stadiumId)}/schedules`),
  setSchedules: (stadiumId: string, dto: CreateStadiumScheduleDTOs[]) =>
    http.put<GetStadiumScheduleDTOs[]>(`/api/stadiums/${id(stadiumId)}/schedules`, dto),

  amenities: (stadiumId: string) => http.get<GetStadiumAmenityDTOs[]>(`/api/stadiums/${id(stadiumId)}/amenities`),
  addAmenity: (stadiumId: string, dto: CreateStadiumAmenityDTOs) =>
    http.post<GetStadiumAmenityDTOs>(`/api/stadiums/${id(stadiumId)}/amenities`, dto),
  updateAmenity: (stadiumId: string, amenityId: string, dto: UpdateStadiumAmenityDTOs) =>
    http.put<GetStadiumAmenityDTOs>(`/api/stadiums/${id(stadiumId)}/amenities/${id(amenityId)}`, dto),
  removeAmenity: (stadiumId: string, amenityId: string) =>
    http.delete(`/api/stadiums/${id(stadiumId)}/amenities/${id(amenityId)}`),

  blockedTimes: (stadiumId: string, from?: string, to?: string) =>
    http.get<GetBlockedTimeDTOs[]>(`/api/stadiums/${id(stadiumId)}/blocked-times`, { query: { from, to } }),
  addBlockedTime: (stadiumId: string, dto: CreateBlockedTimeDTOs) =>
    http.post<GetBlockedTimeDTOs>(`/api/stadiums/${id(stadiumId)}/blocked-times`, dto),
  removeBlockedTime: (stadiumId: string, blockedTimeId: string) =>
    http.delete(`/api/stadiums/${id(stadiumId)}/blocked-times/${id(blockedTimeId)}`),

  photos: (stadiumId: string) => http.get<GetStadiumPhotoDTOs[]>(`/api/stadiums/${id(stadiumId)}/photos`),
  uploadPhotos: (stadiumId: string, files: File[]) => {
    const form = new FormData();
    files.forEach((f) => form.append('files', f));
    return http.upload<GetStadiumPhotoDTOs[]>(`/api/stadiums/${id(stadiumId)}/photos/upload-multiple`, form);
  },
  setPrimaryPhoto: (stadiumId: string, photoId: string) =>
    http.put<boolean>(`/api/stadiums/${id(stadiumId)}/photos/${id(photoId)}/set-primary`),
  removePhoto: (stadiumId: string, photoId: string) => http.delete(`/api/stadiums/${id(stadiumId)}/photos/${id(photoId)}`),

  statistics: (stadiumId: string, from?: string, to?: string) =>
    http.get<StadiumStatisticsDTOs>(`/api/stadiums/${id(stadiumId)}/statistics`, { query: { from, to } }),

  sportTypes: () => http.get<GetSportTypeDTOs[]>('/api/sport-types', { auth: false }),
};
