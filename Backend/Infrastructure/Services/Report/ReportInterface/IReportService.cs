using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.ReportDTOs;
using Domain.Filter;

namespace Infrastructure.Reports.Interfaces;

public interface IReportService
{
    Task<PagedResponse<GetReportDTOs>> GetReportsAsync(ReportFilter filter);
    Task<Response<GetReportDTOs>> GetReportByIdAsync(Guid id);
    Task<PagedResponse<GetReportDTOs>> GetMyReportsAsync(ValidFilter page);
    Task<Response<GetReportDTOs>> CreateReportAsync(CreateReportDTOs dto);
    Task<Response<GetReportDTOs>> ResolveReportAsync(Guid id, ResolveReportDTOs dto);
}
