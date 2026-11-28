using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.StadiumSchedules.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.StadiumSchedules.Repositories;

public class StadiumScheduleRepository(
    DataContext context,
    ILogger<StadiumScheduleRepository> logger) : IStadiumScheduleRepository
{
    public async Task<List<StadiumSchedule>> GetByStadiumIdAsync(Guid stadiumId)
    {
        try
        {
            return await context.StadiumSchedules
                .Where(ss => ss.StadiumId == stadiumId)
                .OrderBy(ss => ss.DayOfWeek)
                .ThenBy(ss => ss.OpenTime)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting schedules for stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<StadiumSchedule?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.StadiumSchedules
                .AsNoTracking()
                .FirstOrDefaultAsync(ss => ss.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting schedule with id: {Id}", id);
            throw;
        }
    }

    public async Task<int> ReplaceAllAsync(Guid stadiumId, List<StadiumSchedule> schedules)
    {
        try
        {
            var existing = await context.StadiumSchedules
                .Where(ss => ss.StadiumId == stadiumId)
                .ToListAsync();

            context.StadiumSchedules.RemoveRange(existing);
            await context.StadiumSchedules.AddRangeAsync(schedules);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while replacing schedules for stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<int> DeleteAsync(StadiumSchedule schedule)
    {
        try
        {
            context.StadiumSchedules.Remove(schedule);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting schedule with id: {Id}", schedule.Id);
            throw;
        }
    }
}
