using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;

namespace Infrastructure.SystemLogs.Interfaces;

public interface ISystemLogRepository
{
    Task<PagedResponse<SystemLog>> GetAllAsync(SystemLogFilter filter);
    Task<int> CreateAsync(SystemLog log);
}
