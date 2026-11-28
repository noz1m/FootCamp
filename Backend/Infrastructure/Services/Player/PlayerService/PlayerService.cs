using Domain.Pagination;
using System.Net;
using Domain.ApiResponse;
using Domain.DTOs.PlayerDTOs;
using Domain.DTOs.TournamentDTOs;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.MatchRequests.Interfaces;
using Infrastructure.Matches.Interfaces;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.Players.Interfaces;
using Infrastructure.Tournaments.Interfaces;
using Infrastructure.Users.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Players.Services;

public class PlayerService(
    ITournamentRepository tournamentRepository,
    IMatchRepository matchRepository,
    IMatchRequestRepository matchRequestRepository,
    IBookingRepository bookingRepository,
    IUserRepository userRepository,
    IPlayerRatingRepository ratingRepository,
    ILogger<PlayerService> logger) : IPlayerService
{
    public async Task<Response<PlayerStatsDTOs>> GetPlayerStatsAsync(string userId)
    {
        try
        {
            var user = await userRepository.GetByIdAsync(userId);
            if (user == null)
                return Response<PlayerStatsDTOs>.Fail("Player not found.", HttpStatusCode.NotFound);

            var matches = await tournamentRepository.GetCompletedMatchesByPlayerAsync(userId);
            var wins = matches.Count(m => m.WinnerId == userId);
            var losses = matches.Count(m => m.WinnerId != null && m.WinnerId != userId);

            // Встречи, в которых пользователь участвовал (создал или присоединился)
            var created = await matchRepository.GetByCreatorIdAsync(userId);
            var joined = (await matchRequestRepository.GetByUserIdAsync(userId))
                .Where(MatchHelper.IsActiveParticipant)
                .Select(r => r.Match)
                .ToList();

            var favoriteGames = created.Concat(joined)
                .Where(m => m.Game != null && m.Status != "cancelled")
                .GroupBy(m => m.Game!.GameName)
                .Select(g => new FavoriteGameDTOs { GameName = g.Key, TimesPlayed = g.Count() })
                .OrderByDescending(g => g.TimesPlayed)
                .Take(5)
                .ToList();

            // Часы игры — завершённые бронирования в компьютерных клубах
            var hoursPlayed = (await bookingRepository.GetByUserIdAsync(userId))
                .Where(b => b.Status == "completed" && b.Stadium.VenueType == "computer_club")
                .Sum(b => (b.EndTime - b.StartTime).TotalHours);

            // Средний KDA — только по матчам, где организатор записал убийства/смерти/ассисты
            var kdas = matches
                .Select(m => m.Player1Id == userId
                    ? (K: m.Player1Kills, D: m.Player1Deaths, A: m.Player1Assists)
                    : (K: m.Player2Kills, D: m.Player2Deaths, A: m.Player2Assists))
                .Where(x => x.K != null && x.D != null)
                .Select(x => EloHelper.Kda(x.K!.Value, x.D!.Value, x.A ?? 0))
                .ToList();

            var overall = (await ratingRepository.GetByUserAsync(userId))
                .FirstOrDefault(r => r.GameName == EloHelper.Overall);
            var elo = overall?.Rating ?? EloHelper.StartRating;

            var stats = new PlayerStatsDTOs
            {
                UserId = user.Id,
                FullName = user.FullName,
                AvatarUrl = user.AvatarUrl,
                MatchesPlayed = matches.Count,
                Wins = wins,
                Losses = losses,
                WinRate = wins + losses == 0 ? 0 : Math.Round(100.0 * wins / (wins + losses), 1),
                TournamentsWon = await tournamentRepository.CountTournamentsWonAsync(userId),
                MeetingsJoined = created.Count(m => m.Status != "cancelled") + joined.Count(m => m.Status != "cancelled"),
                HoursPlayed = Math.Round(hoursPlayed, 1),
                AverageKda = kdas.Count == 0 ? null : Math.Round(kdas.Average(), 2),
                KdaMatches = kdas.Count,
                EloRating = elo,
                Rank = EloHelper.GetRank(elo),
                FavoriteGames = favoriteGames
            };

            return Response<PlayerStatsDTOs>.Success(stats, "Player stats retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting stats for player {UserId}", userId);
            return Response<PlayerStatsDTOs>.Fail("Failed to retrieve player stats.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<AchievementDTOs>>> GetAchievementsAsync(string userId)
    {
        var stats = await GetPlayerStatsAsync(userId);
        if (!stats.IsSuccess)
            return Response<List<AchievementDTOs>>.Fail(stats.Message, (HttpStatusCode)stats.StatusCode);

        return Response<List<AchievementDTOs>>.Success(AchievementHelper.Evaluate(stats.Data!), "Achievements retrieved successfully.");
    }

    public async Task<PagedResponse<PlayerMatchHistoryDTOs>> GetMatchHistoryAsync(string userId, ValidFilter page)
    {
        try
        {
            var user = await userRepository.GetByIdAsync(userId);
            if (user == null)
                return PagedResponse<PlayerMatchHistoryDTOs>.Fail("Player not found.", HttpStatusCode.NotFound);

            var paged = await tournamentRepository.GetCompletedMatchesByPlayerPagedAsync(userId, page.PageNumber, page.PageSize);
            var matches = paged.Data ?? [];

            var history = matches.Select(m =>
            {
                var isPlayer1 = m.Player1Id == userId;
                return new PlayerMatchHistoryDTOs
                {
                    TournamentMatchId = m.Id,
                    TournamentId = m.TournamentId,
                    TournamentName = m.Tournament.Name,
                    GameName = m.Tournament.Match.Game?.GameName,
                    Round = m.Round,
                    OpponentId = isPlayer1 ? m.Player2Id : m.Player1Id,
                    OpponentFullName = isPlayer1 ? m.Player2?.FullName : m.Player1?.FullName,
                    PlayerScore = isPlayer1 ? m.Score1 : m.Score2,
                    OpponentScore = isPlayer1 ? m.Score2 : m.Score1,
                    Result = m.WinnerId == null ? "draw" : m.WinnerId == userId ? "win" : "loss",
                    PlayedAt = m.PlayedAt
                };
            }).ToList();

            return PagedResponse<PlayerMatchHistoryDTOs>.Success(history, paged.TotalRecords, paged.PageNumber, paged.PageSize,
                "Match history retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting match history for player {UserId}", userId);
            return PagedResponse<PlayerMatchHistoryDTOs>.Fail("Failed to retrieve match history.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<LeaderboardEntryDTOs>>> GetLeaderboardAsync(string? game, int top)
    {
        try
        {
            top = Math.Clamp(top, 1, 100);
            var matches = await tournamentRepository.GetCompletedMatchesByGameAsync(game);
            var leaderboard = TournamentHelper.BuildLeaderboard(matches).Take(top).ToList();

            return Response<List<LeaderboardEntryDTOs>>.Success(leaderboard, "Leaderboard retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting leaderboard for game {Game}", game);
            return Response<List<LeaderboardEntryDTOs>>.Fail("Failed to retrieve leaderboard.", HttpStatusCode.InternalServerError);
        }
    }
}
