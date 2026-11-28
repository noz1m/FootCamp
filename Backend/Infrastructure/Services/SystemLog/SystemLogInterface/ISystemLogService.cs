using Domain.ApiResponse;
using Domain.DTOs.SystemLogDTOs;
using Domain.Filter;

namespace Infrastructure.SystemLogs.Interfaces;

public interface ISystemLogService
{
    Task<PagedResponse<GetSystemLogDTOs>> GetLogsAsync(SystemLogFilter filter);
}
