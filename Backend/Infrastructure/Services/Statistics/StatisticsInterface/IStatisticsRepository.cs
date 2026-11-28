using Domain.DTOs.StatisticsDTOs;
using Domain.Entities;

namespace Infrastructure.Statistics.Interfaces;

public interface IStatisticsRepository
{
    Task<List<Booking>> GetStadiumBookingsAsync(Guid stadiumId, DateTime from, DateTime to);
    Task<PlatformStatisticsDTOs> GetPlatformStatisticsAsync();
}
