import { http } from '../http';
import type {
  AchievementDTOs,
  ClubLayoutDTOs,
  CreateComputerClubDTOs,
  CreateMatchDTOs,
  CreateSupportedGameDTOs,
  CreateTournamentDTOs,
  CreateWorkstationDTOs,
  GetComputerClubDTOs,
  GetMatchDTOs,
  GetMatchRequestDTOs,
  GetSupportedGameDTOs,
  GetTournamentDTOs,
  GetWorkstationDTOs,
  LeaderboardEntryDTOs,
  MatchFilter,
  PlayerMatchHistoryDTOs,
  PlayerRatingDTOs,
  PlayerStatsDTOs,
  RecordScoreDTOs,
  StadiumFilter,
  UpdateComputerClubDTOs,
  UpdateWorkstationDTOs,
  WorkstationAvailabilityDTOs,
} from '../generated';
import type { PageParams, QueryParams } from '../types';

const id = (value: string) => encodeURIComponent(value);

export const clubsApi = {
  list: (filter: StadiumFilter) => http.page<GetComputerClubDTOs>('/api/computer-clubs', { query: filter as QueryParams }),
  get: (clubId: string) => http.get<GetComputerClubDTOs>(`/api/computer-clubs/${id(clubId)}`),
  create: (dto: CreateComputerClubDTOs) => http.post<GetComputerClubDTOs>('/api/computer-clubs', dto),
  update: (clubId: string, dto: UpdateComputerClubDTOs) => http.put<GetComputerClubDTOs>(`/api/computer-clubs/${id(clubId)}`, dto),
  remove: (clubId: string) => http.delete(`/api/computer-clubs/${id(clubId)}`),

  workstations: (clubId: string, type?: string) =>
    http.get<GetWorkstationDTOs[]>(`/api/computer-clubs/${id(clubId)}/workstations`, { query: { type } }),
  addWorkstation: (clubId: string, dto: CreateWorkstationDTOs) =>
    http.post<GetWorkstationDTOs>(`/api/computer-clubs/${id(clubId)}/workstations`, dto),
  updateWorkstation: (clubId: string, pcId: string, dto: UpdateWorkstationDTOs) =>
    http.put<GetWorkstationDTOs>(`/api/computer-clubs/${id(clubId)}/workstations/${id(pcId)}`, dto),
  removeWorkstation: (clubId: string, pcId: string) => http.delete(`/api/computer-clubs/${id(clubId)}/workstations/${id(pcId)}`),
  /** date — YYYY-MM-DD (местная дата), time — HH:mm */
  availability: (clubId: string, date: string, time: string, hours: number, type?: string) =>
    http.get<WorkstationAvailabilityDTOs[]>(`/api/computer-clubs/${id(clubId)}/workstations/availability`, {
      query: { date, time, hours, type },
    }),
  layout: (clubId: string, from?: string, to?: string) =>
    http.get<ClubLayoutDTOs>(`/api/computer-clubs/${id(clubId)}/layout`, { query: { from, to } }),

  games: (clubId: string) => http.get<GetSupportedGameDTOs[]>(`/api/computer-clubs/${id(clubId)}/games`),
  addGame: (clubId: string, dto: CreateSupportedGameDTOs) =>
    http.post<GetSupportedGameDTOs>(`/api/computer-clubs/${id(clubId)}/games`, dto),
  updateGame: (clubId: string, gameId: string, dto: CreateSupportedGameDTOs) =>
    http.put<GetSupportedGameDTOs>(`/api/computer-clubs/${id(clubId)}/games/${id(gameId)}`, dto),
  removeGame: (clubId: string, gameId: string) => http.delete(`/api/computer-clubs/${id(clubId)}/games/${id(gameId)}`),
  uploadGameIcon: (clubId: string, gameId: string, file: File) => {
    const form = new FormData();
    form.append('file', file);
    return http.upload<GetSupportedGameDTOs>(`/api/computer-clubs/${id(clubId)}/games/${id(gameId)}/icon`, form);
  },
};

export const cybersportApi = {
  createMeeting: (dto: CreateMatchDTOs) => http.post<GetMatchDTOs>('/api/cybersport/meetings', dto),
  publicMeetings: (filter: MatchFilter) =>
    http.page<GetMatchDTOs>('/api/cybersport/meetings/public', { query: filter as QueryParams }),
  join: (meetingId: string) => http.post<GetMatchRequestDTOs>(`/api/cybersport/meetings/${id(meetingId)}/join`),
  createTournament: (dto: CreateTournamentDTOs) => http.post<GetTournamentDTOs>('/api/cybersport/tournaments', dto),
  bracket: (tournamentId: string) => http.get<GetTournamentDTOs>(`/api/cybersport/tournaments/${id(tournamentId)}/bracket`),
  tournamentForMeeting: (meetingId: string) =>
    http.get<GetTournamentDTOs>(`/api/cybersport/meetings/${id(meetingId)}/tournament`),
  recordScore: (tournamentMatchId: string, dto: RecordScoreDTOs) =>
    http.post<GetTournamentDTOs>(`/api/cybersport/matches/${id(tournamentMatchId)}/score`, dto),
};

export const playersApi = {
  stats: (userId: string) => http.get<PlayerStatsDTOs>(`/api/players/${id(userId)}/stats`),
  history: (userId: string, page: PageParams) =>
    http.page<PlayerMatchHistoryDTOs>(`/api/players/${id(userId)}/match-history`, { query: { ...page } }),
  ratings: (userId: string) => http.get<PlayerRatingDTOs[]>(`/api/players/${id(userId)}/ratings`),
  achievements: (userId: string) => http.get<AchievementDTOs[]>(`/api/players/${id(userId)}/achievements`),
  rankings: (game?: string, top = 50) => http.get<PlayerRatingDTOs[]>('/api/players/rankings', { query: { game, top } }),
  leaderboard: (game?: string, top = 50) =>
    http.get<LeaderboardEntryDTOs[]>('/api/players/leaderboard', { query: { game, top } }),
};
