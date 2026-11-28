using Domain.ApiResponse;
using Domain.DTOs.StadiumScheduleDTOs;

namespace Infrastructure.StadiumSchedules.Interfaces;

public interface IStadiumScheduleService
{
    Task<Response<List<GetStadiumScheduleDTOs>>> GetSchedulesAsync(Guid stadiumId);
    Task<Response<List<GetStadiumScheduleDTOs>>> SetSchedulesAsync(Guid stadiumId, List<CreateStadiumScheduleDTOs> dto);
    Task<Response<bool>> DeleteScheduleAsync(Guid stadiumId, Guid scheduleId);
    Task<Response<List<AvailableSlotDTOs>>> GetAvailableSlotsAsync(Guid stadiumId, DateTime date, int slotMinutes);
}
