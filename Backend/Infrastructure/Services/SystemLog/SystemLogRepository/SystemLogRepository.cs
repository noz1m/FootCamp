using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.Data;
using Infrastructure.SystemLogs.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.SystemLogs.Repositories;

public class SystemLogRepository(
    DataContext context,
    ILogger<SystemLogRepository> logger,
    Pagination<SystemLog> pagination) : ISystemLogRepository
{
    public async Task<PagedResponse<SystemLog>> GetAllAsync(SystemLogFilter filter)
    {
        try
        {
            var query = context.SystemLogs.AsQueryable();

            if (!string.IsNullOrEmpty(filter.UserId))
                query = query.Where(l => l.UserId == filter.UserId);

            if (!string.IsNullOrEmpty(filter.Method))
                query = query.Where(l => l.Method == filter.Method.ToUpper());

            if (!string.IsNullOrEmpty(filter.Path))
                query = query.Where(l => l.Path.ToLower().Contains(filter.Path.ToLower()));

            if (filter.StatusCode != null)
                query = query.Where(l => l.StatusCode == filter.StatusCode);

            if (filter.From != null)
                query = query.Where(l => l.CreatedAt >= filter.From);

            if (filter.To != null)
                query = query.Where(l => l.CreatedAt <= filter.To);

            query = query.OrderByDescending(l => l.CreatedAt);

            return await pagination.GetPagedAsync(query, filter.PageNumber, filter.PageSize);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting system logs");
            throw;
        }
    }

    public async Task<int> CreateAsync(SystemLog log)
    {
        try
        {
            await context.SystemLogs.AddAsync(log);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while writing system log");
            throw;
        }
    }
}
