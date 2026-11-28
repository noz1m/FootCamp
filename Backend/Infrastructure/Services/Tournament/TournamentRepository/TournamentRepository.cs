using Domain.ApiResponse;
using Domain.Pagination;
using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Tournaments.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Tournaments.Repositories;

public class TournamentRepository(
    DataContext context,
    ILogger<TournamentRepository> logger) : ITournamentRepository
{
    public async Task<Tournament?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.Tournaments
                .Include(t => t.Match)
                    .ThenInclude(m => m.Game)
                .Include(t => t.Winner)
                .Include(t => t.Matches)
                    .ThenInclude(m => m.Player1)
                .Include(t => t.Matches)
                    .ThenInclude(m => m.Player2)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting tournament with id: {Id}", id);
            throw;
        }
    }

    public async Task<Tournament?> GetByMatchIdAsync(Guid matchId)
    {
        try
        {
            return await context.Tournaments
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.MatchId == matchId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting tournament for matchId: {MatchId}", matchId);
            throw;
        }
    }

    public async Task<TournamentMatch?> GetTournamentMatchByIdAsync(Guid id)
    {
        try
        {
            return await context.TournamentMatches
                .AsNoTracking()
                .FirstOrDefaultAsync(tm => tm.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting tournament match with id: {Id}", id);
            throw;
        }
    }

    public async Task<List<TournamentMatch>> GetCompletedMatchesByPlayerAsync(string userId)
    {
        try
        {
            return await context.TournamentMatches
                .Include(tm => tm.Tournament)
                    .ThenInclude(t => t.Match)
                        .ThenInclude(m => m.Game)
                .Include(tm => tm.Player1)
                .Include(tm => tm.Player2)
                .Where(tm => tm.Status == "completed" &&
                             tm.Player1Id != null && tm.Player2Id != null &&
                             (tm.Player1Id == userId || tm.Player2Id == userId))
                .OrderByDescending(tm => tm.PlayedAt)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting matches for player: {UserId}", userId);
            throw;
        }
    }

    public async Task<PagedResponse<TournamentMatch>> GetCompletedMatchesByPlayerPagedAsync(string userId, int pageNumber, int pageSize)
    {
        try
        {
            var query = context.TournamentMatches
                .Include(tm => tm.Tournament)
                    .ThenInclude(t => t.Match)
                        .ThenInclude(m => m.Game)
                .Include(tm => tm.Player1)
                .Include(tm => tm.Player2)
                .Where(tm => tm.Status == "completed" &&
                             tm.Player1Id != null && tm.Player2Id != null &&
                             (tm.Player1Id == userId || tm.Player2Id == userId))
                .OrderByDescending(tm => tm.PlayedAt)
                .ThenBy(tm => tm.Id)
                .AsNoTracking();

            return await new Pagination<TournamentMatch>().GetPagedAsync(query, pageNumber, pageSize);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting match history for player: {UserId}", userId);
            throw;
        }
    }

    public async Task<List<TournamentMatch>> GetCompletedMatchesByGameAsync(string? gameName)
    {
        try
        {
            var query = context.TournamentMatches
                .Include(tm => tm.Player1)
                .Include(tm => tm.Player2)
                .Where(tm => tm.Status == "completed" && tm.Player1Id != null && tm.Player2Id != null);

            if (!string.IsNullOrEmpty(gameName))
                query = query.Where(tm => tm.Tournament.Match.Game != null &&
                                          tm.Tournament.Match.Game.GameName.ToLower() == gameName.ToLower());

            return await query.AsNoTracking().ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting completed matches for game: {Game}", gameName);
            throw;
        }
    }

    public async Task<int> CountTournamentsWonAsync(string userId)
    {
        try
        {
            return await context.Tournaments.CountAsync(t => t.WinnerId == userId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while counting tournaments won by: {UserId}", userId);
            throw;
        }
    }

    public async Task<int> CreateAsync(Tournament tournament)
    {
        try
        {
            await context.Tournaments.AddAsync(tournament);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating tournament");
            throw;
        }
    }

    public async Task<int> UpdateAsync(Tournament tournament)
    {
        try
        {
            context.Tournaments.Update(tournament);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating tournament with id: {Id}", tournament.Id);
            throw;
        }
    }
}
