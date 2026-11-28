using Domain.ApiResponse;
using Domain.DTOs.MatchDTOs;
using Domain.DTOs.TournamentDTOs;
using Domain.Filter;
using Infrastructure.Matches.Interfaces;
using Infrastructure.Tournaments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/cybersport")]
public class CybersportController(
    IMatchService matchService,
    ITournamentService tournamentService,
    ILogger<CybersportController> logger) : ControllerBase
{
    // ===== MEETINGS =====

    // Киберспортивная встреча: игра из списка установленных в клубе + формат (casual, 1v1, 2v2, 5v5, tournament)
    [Authorize]
    [HttpPost("meetings")]
    public async Task<IActionResult> CreateMeeting([FromBody] CreateMatchDTOs dto)
    {
        if (dto.GameId == null || string.IsNullOrEmpty(dto.TournamentFormat))
        {
            var badRequest = Response<GetMatchDTOs>.BadRequest("Game and format are required for a cybersport meeting.");
            return StatusCode(badRequest.StatusCode, badRequest);
        }

        logger.LogInformation("Creating cybersport meeting at club: {StadiumId}", dto.StadiumId);
        var result = await matchService.CreateMatchAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    // Поиск открытых встреч: фильтры по игре, формату, уровню
    [HttpGet("meetings/public")]
    public async Task<IActionResult> GetPublicMeetings([FromQuery] MatchFilter filter)
    {
        filter.VenueType ??= "computer_club";
        logger.LogInformation("Getting public cybersport meetings");
        var result = await matchService.GetPublicMatchesAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    // Быстрое присоединение одним кликом
    [Authorize]
    [HttpPost("meetings/{id:guid}/join")]
    public async Task<IActionResult> Join(Guid id)
    {
        logger.LogInformation("Joining cybersport meeting: {Id}", id);
        var result = await matchService.JoinPublicMatchAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // ===== TOURNAMENTS =====

    // Создание турнирной сетки (Single Elimination / Round Robin) с автоматическим созданием матчей
    [Authorize]
    [HttpPost("tournaments")]
    public async Task<IActionResult> CreateTournament([FromBody] CreateTournamentDTOs dto)
    {
        logger.LogInformation("Creating tournament for meeting: {MatchId}", dto.MatchId);
        var result = await tournamentService.CreateTournamentAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("tournaments/{id:guid}/bracket")]
    public async Task<IActionResult> GetBracket(Guid id)
    {
        logger.LogInformation("Getting bracket for tournament: {Id}", id);
        var result = await tournamentService.GetBracketAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("meetings/{id:guid}/tournament")]
    public async Task<IActionResult> GetTournamentByMeeting(Guid id)
    {
        logger.LogInformation("Getting tournament for meeting: {Id}", id);
        var result = await tournamentService.GetByMatchIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // Ведение счёта матча турнира (организатор)
    [Authorize]
    [HttpPost("matches/{id:guid}/score")]
    public async Task<IActionResult> RecordScore(Guid id, [FromBody] RecordScoreDTOs dto)
    {
        logger.LogInformation("Recording score for tournament match: {Id}", id);
        var result = await tournamentService.RecordScoreAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }
}
