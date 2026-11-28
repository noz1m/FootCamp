using Domain.ApiResponse;
using Domain.Entities;

namespace Infrastructure.Tournaments.Interfaces;

public interface ITournamentRepository
{
    Task<Tournament?> GetByIdAsync(Guid id);
    Task<Tournament?> GetByMatchIdAsync(Guid matchId);
    Task<TournamentMatch?> GetTournamentMatchByIdAsync(Guid id);
    Task<List<TournamentMatch>> GetCompletedMatchesByPlayerAsync(string userId);
    Task<PagedResponse<TournamentMatch>> GetCompletedMatchesByPlayerPagedAsync(string userId, int pageNumber, int pageSize);
    Task<List<TournamentMatch>> GetCompletedMatchesByGameAsync(string? gameName);
    Task<int> CountTournamentsWonAsync(string userId);
    Task<int> CreateAsync(Tournament tournament);
    Task<int> UpdateAsync(Tournament tournament);
}
