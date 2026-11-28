using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.MatchDTOs;
using Domain.DTOs.MatchRequestDTOs;
using Domain.Filter;

namespace Infrastructure.Matches.Interfaces;

public interface IMatchService
{
    Task<PagedResponse<GetMatchDTOs>> GetAllMatchesAsync(MatchFilter filter);
    Task<Response<GetMatchDTOs>> GetMatchByIdAsync(Guid id);
    Task<PagedResponse<GetMatchDTOs>> GetMatchesByStadiumIdAsync(Guid stadiumId, ValidFilter page);
    Task<PagedResponse<GetMatchDTOs>> GetUpcomingMatchesAsync(ValidFilter page);
    Task<PagedResponse<GetMatchDTOs>> GetPastMatchesAsync(ValidFilter page);
    Task<PagedResponse<GetMatchDTOs>> GetMatchesByDateAsync(DateTime date, ValidFilter page);
    Task<Response<GetMatchDTOs>> CreateMatchAsync(CreateMatchDTOs dto);
    Task<Response<GetMatchDTOs>> UpdateMatchAsync(Guid id, UpdateMatchDTOs dto);
    Task<Response<bool>> UpdateMatchStatusAsync(Guid id, string status);
    Task<Response<bool>> DeleteMatchAsync(Guid id);

    // Встречи: мои встречи, отмена, приглашения
    Task<PagedResponse<GetMatchDTOs>> GetMyMatchesAsync(ValidFilter page);
    Task<Response<bool>> CancelMatchAsync(Guid id);
    Task<Response<GetMatchRequestDTOs>> InviteAsync(Guid matchId, InviteToMatchDTOs dto);
    Task<Response<bool>> RespondToInvitationAsync(Guid invitationId, bool accept);

    // Киберспорт: публичные встречи, быстрое присоединение, роли участников
    Task<PagedResponse<GetMatchDTOs>> GetPublicMatchesAsync(MatchFilter filter);
    Task<Response<GetMatchRequestDTOs>> JoinPublicMatchAsync(Guid matchId);
    Task<Response<GetMatchRequestDTOs>> SetParticipantRoleAsync(Guid matchId, Guid participantId, SetParticipantRoleDTOs dto);
}