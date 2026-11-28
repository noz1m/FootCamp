using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;

namespace Infrastructure.Reports.Interfaces;

public interface IReportRepository
{
    Task<PagedResponse<Report>> GetAllAsync(ReportFilter filter);
    Task<Report?> GetByIdAsync(Guid id);
    Task<bool> HasPendingReportAsync(string reporterId, string entityType, string entityId);
    Task<int> GetPendingCountAsync();
    Task<int> CreateAsync(Report report);
    Task<int> UpdateAsync(Report report);
}
