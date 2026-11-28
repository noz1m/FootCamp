using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.Data;
using Infrastructure.Reports.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Reports.Repositories;

public class ReportRepository(
    DataContext context,
    ILogger<ReportRepository> logger,
    Pagination<Report> pagination) : IReportRepository
{
    public async Task<PagedResponse<Report>> GetAllAsync(ReportFilter filter)
    {
        try
        {
            var query = context.Reports
                .Include(r => r.Reporter)
                .AsQueryable();

            if (!string.IsNullOrEmpty(filter.Status))
                query = query.Where(r => r.Status == filter.Status.ToLower());

            if (!string.IsNullOrEmpty(filter.EntityType))
                query = query.Where(r => r.EntityType == filter.EntityType.ToLower());

            if (!string.IsNullOrEmpty(filter.ReporterId))
                query = query.Where(r => r.ReporterId == filter.ReporterId);

            if (filter.From != null)
                query = query.Where(r => r.CreatedAt >= filter.From);

            if (filter.To != null)
                query = query.Where(r => r.CreatedAt <= filter.To);

            query = query.OrderByDescending(r => r.CreatedAt);

            return await pagination.GetPagedAsync(query, filter.PageNumber, filter.PageSize);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting reports");
            throw;
        }
    }

    public async Task<Report?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.Reports
                .Include(r => r.Reporter)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting report with id: {Id}", id);
            throw;
        }
    }

    public async Task<bool> HasPendingReportAsync(string reporterId, string entityType, string entityId)
    {
        try
        {
            return await context.Reports.AnyAsync(r =>
                r.ReporterId == reporterId &&
                r.EntityType == entityType &&
                r.EntityId == entityId &&
                r.Status == "pending");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while checking pending report for {EntityType} {EntityId}", entityType, entityId);
            throw;
        }
    }

    public async Task<int> GetPendingCountAsync()
    {
        try
        {
            return await context.Reports.CountAsync(r => r.Status == "pending");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while counting pending reports");
            throw;
        }
    }

    public async Task<int> CreateAsync(Report report)
    {
        try
        {
            await context.Reports.AddAsync(report);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating report");
            throw;
        }
    }

    public async Task<int> UpdateAsync(Report report)
    {
        try
        {
            context.Reports.Update(report);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating report with id: {Id}", report.Id);
            throw;
        }
    }
}
