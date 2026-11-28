using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.PlayerDTOs;
using Domain.DTOs.TournamentDTOs;

namespace Infrastructure.Players.Interfaces;

// Статистика игроков строится по турнирным матчам, встречам и бронированиям — отдельной таблицы нет
public interface IPlayerService
{
    Task<Response<PlayerStatsDTOs>> GetPlayerStatsAsync(string userId);
    Task<PagedResponse<PlayerMatchHistoryDTOs>> GetMatchHistoryAsync(string userId, ValidFilter page);
    Task<Response<List<AchievementDTOs>>> GetAchievementsAsync(string userId);
    Task<Response<List<LeaderboardEntryDTOs>>> GetLeaderboardAsync(string? game, int top);
}
