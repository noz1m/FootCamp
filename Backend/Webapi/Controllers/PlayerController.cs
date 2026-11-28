using Domain.Pagination;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.Players.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/players")]
public class PlayerController(
    IPlayerService playerService,
    IPlayerRatingService ratingService,
    ILogger<PlayerController> logger) : ControllerBase
{
    // ELO-рейтинги игрока: общий и по каждой игре, с рангом (Bronze … Diamond)
    [HttpGet("{userId}/ratings")]
    public async Task<IActionResult> GetRatings(string userId)
    {
        logger.LogInformation("Getting ratings for player: {UserId}", userId);
        var result = await ratingService.GetPlayerRatingsAsync(userId);
        return StatusCode(result.StatusCode, result);
    }

    // Достижения и бейджи (полученные и прогресс по остальным)
    [HttpGet("{userId}/achievements")]
    public async Task<IActionResult> GetAchievements(string userId)
    {
        logger.LogInformation("Getting achievements for player: {UserId}", userId);
        var result = await playerService.GetAchievementsAsync(userId);
        return StatusCode(result.StatusCode, result);
    }

    // Топ игроков по ELO (общий или по конкретной игре)
    [HttpGet("rankings")]
    public async Task<IActionResult> GetRankings([FromQuery] string? game, [FromQuery] int top = 50)
    {
        logger.LogInformation("Getting ELO rankings for game: {Game}", game);
        var result = await ratingService.GetRankingsAsync(game, top);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{userId}/stats")]
    public async Task<IActionResult> GetStats(string userId)
    {
        logger.LogInformation("Getting stats for player: {UserId}", userId);
        var result = await playerService.GetPlayerStatsAsync(userId);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{userId}/match-history")]
    public async Task<IActionResult> GetMatchHistory(string userId, [FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting match history for player: {UserId}", userId);
        var result = await playerService.GetMatchHistoryAsync(userId, page);
        return StatusCode(result.StatusCode, result);
    }

    // Топ игроков (по всем играм или по конкретной игре)
    [HttpGet("leaderboard")]
    public async Task<IActionResult> GetLeaderboard([FromQuery] string? game, [FromQuery] int top = 50)
    {
        logger.LogInformation("Getting leaderboard for game: {Game}", game);
        var result = await playerService.GetLeaderboardAsync(game, top);
        return StatusCode(result.StatusCode, result);
    }
}
