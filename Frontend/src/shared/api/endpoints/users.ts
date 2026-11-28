import { http } from '../http';
import type { GetUserDTO, UpdateUserDTO, UserFilter, UserSearchDTO } from '../generated';
import type { QueryParams } from '../types';

export const usersApi = {
  me: () => http.get<GetUserDTO>('/api/users/me'),
  updateMe: (dto: UpdateUserDTO) => http.put<GetUserDTO>('/api/users/me', dto),
  uploadAvatar: (file: File) => {
    const form = new FormData();
    form.append('file', file);
    return http.upload<GetUserDTO>('/api/users/me/avatar', form);
  },
  search: (query: string) => http.get<UserSearchDTO[]>('/api/users/search', { query: { query } }),

  // админ
  list: (filter: UserFilter) => http.page<GetUserDTO>('/api/admin/users', { query: filter as QueryParams }),
  block: (id: string) => http.put<boolean>(`/api/admin/users/${encodeURIComponent(id)}/block`),
  unblock: (id: string) => http.put<boolean>(`/api/admin/users/${encodeURIComponent(id)}/unblock`),
  changeRole: (id: string, newRole: string) =>
    http.put<boolean>(`/api/users/${encodeURIComponent(id)}/change-role`, undefined, { query: { newRole } }),
};
