import { http } from '../http';
import type {
  CreateSportTypeDTOs,
  GetSportTypeDTOs,
  GetStadiumDTOs,
  GetSystemLogDTOs,
  PlatformStatisticsDTOs,
  StadiumFilter,
  SystemLogFilter,
  UpdateSportTypeDTOs,
} from '../generated';
import type { QueryParams } from '../types';

const id = (value: string) => encodeURIComponent(value);

export const adminApi = {
  statistics: () => http.get<PlatformStatisticsDTOs>('/api/admin/statistics'),
  stadiums: (filter: StadiumFilter) => http.page<GetStadiumDTOs>('/api/admin/stadiums', { query: filter as QueryParams }),
  approve: (stadiumId: string) => http.put<boolean>(`/api/admin/stadiums/${id(stadiumId)}/approve`),
  reject: (stadiumId: string, reason: string) => http.put<boolean>(`/api/admin/stadiums/${id(stadiumId)}/reject`, { reason }),
  removeStadium: (stadiumId: string) => http.delete(`/api/admin/stadiums/${id(stadiumId)}`),
  logs: (filter: SystemLogFilter) => http.page<GetSystemLogDTOs>('/api/admin/logs', { query: filter as QueryParams }),

  createSportType: (dto: CreateSportTypeDTOs) => http.post<GetSportTypeDTOs>('/api/sport-types', dto),
  updateSportType: (sportTypeId: string, dto: UpdateSportTypeDTOs) =>
    http.put<GetSportTypeDTOs>(`/api/sport-types/${id(sportTypeId)}`, dto),
  removeSportType: (sportTypeId: string) => http.delete(`/api/sport-types/${id(sportTypeId)}`),
};
