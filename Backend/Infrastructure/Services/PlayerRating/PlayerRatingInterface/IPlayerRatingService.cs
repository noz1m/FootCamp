using Domain.ApiResponse;
using Domain.DTOs.PlayerDTOs;

namespace Infrastructure.PlayerRatings.Interfaces;

public interface IPlayerRatingService
{
    // Пересчёт ELO после матча: общий рейтинг + рейтинг по игре (если указана).
    // winnerId == null — ничья.
    Task ApplyMatchResultAsync(string player1Id, string player2Id, string? winnerId, string? gameName);

    Task<Response<List<PlayerRatingDTOs>>> GetPlayerRatingsAsync(string userId);
    Task<Response<List<PlayerRatingDTOs>>> GetRankingsAsync(string? game, int top);
}
