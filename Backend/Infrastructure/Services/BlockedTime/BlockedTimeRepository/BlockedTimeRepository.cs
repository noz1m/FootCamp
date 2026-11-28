using Domain.Entities;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.BlockedTimes.Repositories;

public class BlockedTimeRepository(
    DataContext context,
    ILogger<BlockedTimeRepository> logger) : IBlockedTimeRepository
{
    public async Task<List<BlockedTime>> GetByStadiumIdAsync(Guid stadiumId, DateTime? from, DateTime? to)
    {
        try
        {
            var query = context.BlockedTimes
                .Where(bt => bt.StadiumId == stadiumId);

            if (from != null)
                query = query.Where(bt => bt.EndTime > from);

            if (to != null)
                query = query.Where(bt => bt.StartTime < to);

            return await query
                .OrderBy(bt => bt.StartTime)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting blocked times for stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<BlockedTime?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.BlockedTimes
                .AsNoTracking()
                .FirstOrDefaultAsync(bt => bt.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting blocked time with id: {Id}", id);
            throw;
        }
    }

    public async Task<List<BlockedTime>> GetOverlappingAsync(Guid stadiumId, DateTime startTime, DateTime endTime, List<Guid>? workstationIds)
    {
        try
        {
            var query = context.BlockedTimes
                .Where(bt => bt.StadiumId == stadiumId &&
                             bt.StartTime < endTime &&
                             bt.EndTime > startTime);

            query = workstationIds == null
                ? query.Where(bt => bt.WorkstationId == null)
                : query.Where(bt => bt.WorkstationId == null || workstationIds.Contains(bt.WorkstationId.Value));

            return await query.AsNoTracking().ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while checking blocked times for stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<int> CreateAsync(BlockedTime blockedTime)
    {
        try
        {
            await context.BlockedTimes.AddAsync(blockedTime);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating blocked time");
            throw;
        }
    }

    public async Task<int> DeleteAsync(BlockedTime blockedTime)
    {
        try
        {
            context.BlockedTimes.Remove(blockedTime);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting blocked time with id: {Id}", blockedTime.Id);
            throw;
        }
    }
}
