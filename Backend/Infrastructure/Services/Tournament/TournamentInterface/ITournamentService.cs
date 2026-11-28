using Domain.ApiResponse;
using Domain.DTOs.TournamentDTOs;

namespace Infrastructure.Tournaments.Interfaces;

public interface ITournamentService
{
    Task<Response<GetTournamentDTOs>> CreateTournamentAsync(CreateTournamentDTOs dto);
    Task<Response<GetTournamentDTOs>> GetBracketAsync(Guid tournamentId);
    Task<Response<GetTournamentDTOs>> GetByMatchIdAsync(Guid matchId);
    Task<Response<GetTournamentDTOs>> RecordScoreAsync(Guid tournamentMatchId, RecordScoreDTOs dto);
}
