using System.Net;
using Domain.ApiResponse;
using Domain.DTOs.PlayerDTOs;
using Domain.Entities;
using Infrastructure.Helpers;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.Users.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.PlayerRatings.Services;

public class PlayerRatingService(
    IPlayerRatingRepository ratingRepository,
    IUserRepository userRepository,
    ILogger<PlayerRatingService> logger) : IPlayerRatingService
{
    public async Task ApplyMatchResultAsync(string player1Id, string player2Id, string? winnerId, string? gameName)
    {
        var score1 = winnerId == null ? 0.5 : winnerId == player1Id ? 1.0 : 0.0;

        var games = new List<string> { EloHelper.Overall };
        if (!string.IsNullOrWhiteSpace(gameName) && !gameName.Equals(EloHelper.Overall, StringComparison.OrdinalIgnoreCase))
            games.Add(gameName);

        foreach (var game in games)
        {
            var r1 = await ratingRepository.GetOrCreateAsync(player1Id, game);
            var r2 = await ratingRepository.GetOrCreateAsync(player2Id, game);

            (r1.Rating, r2.Rating) = EloHelper.Calculate(r1.Rating, r2.Rating, score1);

            Record(r1, score1);
            Record(r2, 1 - score1);
        }

        await ratingRepository.SaveChangesAsync();
    }

    private static void Record(PlayerRating rating, double score)
    {
        rating.MatchesPlayed++;
        if (score == 1) rating.Wins++;
        else if (score == 0) rating.Losses++;
        else rating.Draws++;
        rating.UpdatedAt = DateTime.UtcNow;
    }

    private static PlayerRatingDTOs ToDto(PlayerRating r, int position) => new()
    {
        Position = position,
        UserId = r.UserId,
        FullName = r.User?.FullName ?? string.Empty,
        AvatarUrl = r.User?.AvatarUrl,
        GameName = r.GameName,
        Rating = r.Rating,
        Rank = EloHelper.GetRank(r.Rating),
        MatchesPlayed = r.MatchesPlayed,
        Wins = r.Wins,
        Losses = r.Losses,
        Draws = r.Draws
    };

    public async Task<Response<List<PlayerRatingDTOs>>> GetPlayerRatingsAsync(string userId)
    {
        try
        {
            var user = await userRepository.GetByIdAsync(userId);
            if (user == null)
                return Response<List<PlayerRatingDTOs>>.Fail("Player not found.", HttpStatusCode.NotFound);

            var ratings = await ratingRepository.GetByUserAsync(userId);

            // У нового игрока ещё нет записей — показываем стартовый общий рейтинг
            if (ratings.All(r => r.GameName != EloHelper.Overall))
                ratings.Insert(0, new PlayerRating { UserId = userId, User = user, GameName = EloHelper.Overall, Rating = EloHelper.StartRating });

            var dto = ratings.Select(r => ToDto(r, 0)).ToList();
            return Response<List<PlayerRatingDTOs>>.Success(dto, "Player ratings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting ratings for player {UserId}", userId);
            return Response<List<PlayerRatingDTOs>>.Fail("Failed to retrieve player ratings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<PlayerRatingDTOs>>> GetRankingsAsync(string? game, int top)
    {
        try
        {
            top = Math.Clamp(top, 1, 100);
            var gameName = string.IsNullOrWhiteSpace(game) ? EloHelper.Overall : game.Trim();

            var ratings = await ratingRepository.GetTopAsync(gameName, top);
            var dto = ratings.Select((r, i) => ToDto(r, i + 1)).ToList();

            return Response<List<PlayerRatingDTOs>>.Success(dto, "Player rankings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting rankings for game {Game}", game);
            return Response<List<PlayerRatingDTOs>>.Fail("Failed to retrieve player rankings.", HttpStatusCode.InternalServerError);
        }
    }
}
