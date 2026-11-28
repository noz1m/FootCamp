using System.Net;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.SystemLogDTOs;
using Domain.Filter;
using Infrastructure.Helpers;
using Infrastructure.SystemLogs.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.SystemLogs.Services;

public class SystemLogService(
    ISystemLogRepository systemLogRepository,
    ILogger<SystemLogService> logger,
    IMapper mapper) : ISystemLogService
{
    public async Task<PagedResponse<GetSystemLogDTOs>> GetLogsAsync(SystemLogFilter filter)
    {
        try
        {
            if (filter.From != null) filter.From = ScheduleHelper.ToUtc(filter.From.Value);
            if (filter.To != null) filter.To = ScheduleHelper.ToUtc(filter.To.Value);

            var result = await systemLogRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetSystemLogDTOs>>(result.Data ?? []);
            return PagedResponse<GetSystemLogDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "System logs retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting system logs");
            return PagedResponse<GetSystemLogDTOs>.Fail("Failed to retrieve system logs.", HttpStatusCode.InternalServerError);
        }
    }
}
