using Domain.Entities;

namespace Infrastructure.StadiumSchedules.Interfaces;

public interface IStadiumScheduleRepository
{
    Task<List<StadiumSchedule>> GetByStadiumIdAsync(Guid stadiumId);
    Task<StadiumSchedule?> GetByIdAsync(Guid id);
    Task<int> ReplaceAllAsync(Guid stadiumId, List<StadiumSchedule> schedules);
    Task<int> DeleteAsync(StadiumSchedule schedule);
}
