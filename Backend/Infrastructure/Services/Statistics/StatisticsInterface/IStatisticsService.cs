using Domain.ApiResponse;
using Domain.DTOs.StatisticsDTOs;

namespace Infrastructure.Statistics.Interfaces;

public interface IStatisticsService
{
    Task<Response<StadiumStatisticsDTOs>> GetStadiumStatisticsAsync(Guid stadiumId, DateTime? from, DateTime? to);
    Task<Response<PlatformStatisticsDTOs>> GetPlatformStatisticsAsync();
}
