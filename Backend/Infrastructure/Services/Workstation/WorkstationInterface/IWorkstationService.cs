using Domain.ApiResponse;
using Domain.DTOs.WorkstationDTOs;

namespace Infrastructure.Workstations.Interfaces;

public interface IWorkstationService
{
    Task<Response<List<GetWorkstationDTOs>>> GetWorkstationsAsync(Guid clubId, string? workstationType);
    Task<Response<GetWorkstationDTOs>> CreateWorkstationAsync(Guid clubId, CreateWorkstationDTOs dto);
    Task<Response<GetWorkstationDTOs>> UpdateWorkstationAsync(Guid clubId, Guid workstationId, UpdateWorkstationDTOs dto);
    Task<Response<bool>> DeleteWorkstationAsync(Guid clubId, Guid workstationId);
    Task<Response<List<WorkstationAvailabilityDTOs>>> GetAvailabilityAsync(Guid clubId, DateTime startTime, DateTime endTime, string? workstationType);
    Task<Response<ClubLayoutDTOs>> GetLayoutAsync(Guid clubId, DateTime? startTime, DateTime? endTime);
}
