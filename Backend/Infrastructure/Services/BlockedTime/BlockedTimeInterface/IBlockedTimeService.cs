using Domain.ApiResponse;
using Domain.DTOs.BlockedTimeDTOs;

namespace Infrastructure.BlockedTimes.Interfaces;

public interface IBlockedTimeService
{
    Task<Response<List<GetBlockedTimeDTOs>>> GetBlockedTimesAsync(Guid stadiumId, DateTime? from, DateTime? to);
    Task<Response<GetBlockedTimeDTOs>> CreateBlockedTimeAsync(Guid stadiumId, CreateBlockedTimeDTOs dto);
    Task<Response<bool>> DeleteBlockedTimeAsync(Guid stadiumId, Guid blockedTimeId);
}
