using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.TournamentDTOs;
using Domain.Entities;
using Infrastructure.Helpers;
using Infrastructure.Matches.Interfaces;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.Tournaments.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Tournaments.Services;

public class TournamentService(
    ITournamentRepository tournamentRepository,
    IMatchRepository matchRepository,
    IPlayerRatingService playerRatingService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<TournamentService> logger,
    IMapper mapper) : ITournamentService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private GetTournamentDTOs MapWithStandings(Tournament tournament)
    {
        var dto = mapper.Map<GetTournamentDTOs>(tournament);
        dto.Standings = TournamentHelper.BuildLeaderboard(tournament.Matches);
        return dto;
    }

    public async Task<Response<GetTournamentDTOs>> CreateTournamentAsync(CreateTournamentDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetTournamentDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var match = await matchRepository.GetByIdAsync(dto.MatchId);
            if (match == null)
                return Response<GetTournamentDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            if (match.CreatorId != userId)
                return Response<GetTournamentDTOs>.Fail("Only the organizer can create a tournament.", HttpStatusCode.Forbidden);

            if (match.Status == "cancelled")
                return Response<GetTournamentDTOs>.Fail("Match is cancelled.", HttpStatusCode.BadRequest);

            if (await tournamentRepository.GetByMatchIdAsync(dto.MatchId) != null)
                return Response<GetTournamentDTOs>.Fail("A tournament already exists for this match.", HttpStatusCode.Conflict);

            // Участники турнира: организатор + принятые/одобренные игроки, порядок — случайный
            var players = match.Requests
                .Where(MatchHelper.IsActiveParticipant)
                .Select(r => r.UserId)
                .Prepend(match.CreatorId)
                .Distinct()
                .OrderBy(_ => Random.Shared.Next())
                .ToList();

            if (players.Count < 2)
                return Response<GetTournamentDTOs>.Fail("At least 2 participants are required to start a tournament.", HttpStatusCode.BadRequest);

            var tournament = new Tournament
            {
                Id = Guid.NewGuid(),
                MatchId = match.Id,
                Name = dto.Name,
                Format = dto.Format.ToLower(),
                Status = "in_progress",
                CreatedAt = DateTime.UtcNow
            };

            // Автоматическое создание матчей
            tournament.Matches = tournament.Format switch
            {
                "round_robin" => TournamentHelper.GenerateRoundRobin(tournament.Id, players),
                "double_elimination" => TournamentHelper.GenerateDoubleElimination(tournament.Id, players),
                _ => TournamentHelper.GenerateSingleElimination(tournament.Id, players)
            };

            // Сетка из 2 игроков с bye невозможна, но турнир из одного раунда может завершиться сразу
            CompleteIfFinished(tournament);

            await tournamentRepository.CreateAsync(tournament);

            var result = await tournamentRepository.GetByIdAsync(tournament.Id);
            return Response<GetTournamentDTOs>.Created(MapWithStandings(result!), "Tournament created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating tournament for match {MatchId}", dto.MatchId);
            return Response<GetTournamentDTOs>.Fail("Failed to create tournament.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetTournamentDTOs>> GetBracketAsync(Guid tournamentId)
    {
        try
        {
            var tournament = await tournamentRepository.GetByIdAsync(tournamentId);
            if (tournament == null)
                return Response<GetTournamentDTOs>.Fail("Tournament not found.", HttpStatusCode.NotFound);

            return Response<GetTournamentDTOs>.Success(MapWithStandings(tournament), "Tournament bracket retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting bracket for tournament {TournamentId}", tournamentId);
            return Response<GetTournamentDTOs>.Fail("Failed to retrieve tournament bracket.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetTournamentDTOs>> GetByMatchIdAsync(Guid matchId)
    {
        try
        {
            var tournament = await tournamentRepository.GetByMatchIdAsync(matchId);
            if (tournament == null)
                return Response<GetTournamentDTOs>.Fail("Tournament not found for this match.", HttpStatusCode.NotFound);

            return await GetBracketAsync(tournament.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting tournament for match {MatchId}", matchId);
            return Response<GetTournamentDTOs>.Fail("Failed to retrieve tournament.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetTournamentDTOs>> RecordScoreAsync(Guid tournamentMatchId, RecordScoreDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetTournamentDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var tournamentMatch = await tournamentRepository.GetTournamentMatchByIdAsync(tournamentMatchId);
            if (tournamentMatch == null)
                return Response<GetTournamentDTOs>.Fail("Tournament match not found.", HttpStatusCode.NotFound);

            var tournament = await tournamentRepository.GetByIdAsync(tournamentMatch.TournamentId);
            if (tournament == null)
                return Response<GetTournamentDTOs>.Fail("Tournament not found.", HttpStatusCode.NotFound);

            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (tournament.Match.CreatorId != userId && !isAdmin)
                return Response<GetTournamentDTOs>.Fail("Only the organizer can record scores.", HttpStatusCode.Forbidden);

            if (tournament.Status == "completed")
                return Response<GetTournamentDTOs>.Fail("Tournament is already completed.", HttpStatusCode.BadRequest);

            var match = tournament.Matches.First(m => m.Id == tournamentMatchId);
            if (match.Status != "scheduled")
                return Response<GetTournamentDTOs>.Fail(
                    match.Status == "completed" ? "Score has already been recorded." : "Players for this match are not determined yet.",
                    HttpStatusCode.BadRequest);

            var isElimination = tournament.Format is "single_elimination" or "double_elimination";
            if (isElimination && dto.Score1 == dto.Score2)
                return Response<GetTournamentDTOs>.Fail("Draws are not allowed in elimination matches.", HttpStatusCode.BadRequest);

            match.Score1 = dto.Score1;
            match.Score2 = dto.Score2;
            match.WinnerId = dto.Score1 == dto.Score2 ? null : dto.Score1 > dto.Score2 ? match.Player1Id : match.Player2Id;
            match.Status = "completed";
            match.PlayedAt = DateTime.UtcNow;

            match.Player1Kills = dto.Player1Kills;
            match.Player1Deaths = dto.Player1Deaths;
            match.Player1Assists = dto.Player1Assists;
            match.Player2Kills = dto.Player2Kills;
            match.Player2Deaths = dto.Player2Deaths;
            match.Player2Assists = dto.Player2Assists;

            if (tournament.Format == "double_elimination")
                TournamentHelper.ResolveDoubleElimination(tournament.Matches);
            else if (isElimination)
                TournamentHelper.AdvanceWinner(tournament.Matches, match);

            CompleteIfFinished(tournament);

            // Данные для ELO запоминаем до очистки навигационных свойств
            var gameName = tournament.Match.Game?.GameName;
            var (player1Id, player2Id, winnerId) = (match.Player1Id!, match.Player2Id!, match.WinnerId);

            // Сохраняем только турнир и его матчи — без графа пользователей
            tournament.Match = null!;
            tournament.Winner = null;
            foreach (var m in tournament.Matches)
            {
                m.Player1 = null;
                m.Player2 = null;
                m.Tournament = null!;
            }
            await tournamentRepository.UpdateAsync(tournament);

            // Счёт уже сохранён — ошибка пересчёта рейтинга не должна его отменять
            try
            {
                await playerRatingService.ApplyMatchResultAsync(player1Id, player2Id, winnerId, gameName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to update ELO ratings for tournament match {Id}", tournamentMatchId);
            }

            var result = await tournamentRepository.GetByIdAsync(tournament.Id);
            return Response<GetTournamentDTOs>.Success(MapWithStandings(result!), "Score recorded successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while recording score for tournament match {Id}", tournamentMatchId);
            return Response<GetTournamentDTOs>.Fail("Failed to record score.", HttpStatusCode.InternalServerError);
        }
    }

    private static void CompleteIfFinished(Tournament tournament)
    {
        if (tournament.Matches.Any(m => m.Status != "completed"))
            return;

        tournament.Status = "completed";
        tournament.CompletedAt = DateTime.UtcNow;
        tournament.WinnerId = tournament.Format switch
        {
            "single_elimination" => tournament.Matches.OrderByDescending(m => m.Round).First().WinnerId,
            "double_elimination" => tournament.Matches.First(m => m.Bracket == TournamentHelper.GrandFinal).WinnerId,
            _ => TournamentHelper.BuildLeaderboard(tournament.Matches).FirstOrDefault()?.UserId
        };
    }
}
