using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.StadiumScheduleDTOs;
using Domain.Entities;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.StadiumSchedules.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.StadiumSchedules.Services;

public class StadiumScheduleService(
    IStadiumScheduleRepository scheduleRepository,
    IStadiumRepository stadiumRepository,
    IBookingRepository bookingRepository,
    IBlockedTimeRepository blockedTimeRepository,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<StadiumScheduleService> logger,
    IMapper mapper) : IStadiumScheduleService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<Response<List<GetStadiumScheduleDTOs>>> GetSchedulesAsync(Guid stadiumId)
    {
        try
        {
            var schedules = await scheduleRepository.GetByStadiumIdAsync(stadiumId);
            var dto = mapper.Map<List<GetStadiumScheduleDTOs>>(schedules);
            return Response<List<GetStadiumScheduleDTOs>>.Success(dto, "Schedules retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting schedules for stadium: {StadiumId}", stadiumId);
            return Response<List<GetStadiumScheduleDTOs>>.Fail("Failed to retrieve schedules.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<GetStadiumScheduleDTOs>>> SetSchedulesAsync(Guid stadiumId, List<CreateStadiumScheduleDTOs> dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<List<GetStadiumScheduleDTOs>>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<List<GetStadiumScheduleDTOs>>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != userId)
                return Response<List<GetStadiumScheduleDTOs>>.Fail("You are not authorized to manage this stadium's schedule.", HttpStatusCode.Forbidden);

            foreach (var item in dto)
            {
                // CloseTime = 00:00 — работа до полуночи
                if (item.CloseTime != TimeOnly.MinValue && item.CloseTime <= item.OpenTime)
                    return Response<List<GetStadiumScheduleDTOs>>.Fail(
                        $"Close time must be after open time (day {item.DayOfWeek}).", HttpStatusCode.BadRequest);
            }

            var schedules = dto.Select(item =>
            {
                var schedule = mapper.Map<StadiumSchedule>(item);
                schedule.Id = Guid.NewGuid();
                schedule.StadiumId = stadiumId;
                return schedule;
            }).ToList();

            await scheduleRepository.ReplaceAllAsync(stadiumId, schedules);
            await cache.RemoveAsync(CacheKeys.StadiumById(stadiumId));

            var result = await scheduleRepository.GetByStadiumIdAsync(stadiumId);
            var resultDto = mapper.Map<List<GetStadiumScheduleDTOs>>(result);
            return Response<List<GetStadiumScheduleDTOs>>.Success(resultDto, "Schedule updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while setting schedules for stadium: {StadiumId}", stadiumId);
            return Response<List<GetStadiumScheduleDTOs>>.Fail("Failed to update schedule.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteScheduleAsync(Guid stadiumId, Guid scheduleId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != userId)
                return Response<bool>.Fail("You are not authorized to manage this stadium's schedule.", HttpStatusCode.Forbidden);

            var schedule = await scheduleRepository.GetByIdAsync(scheduleId);
            if (schedule == null || schedule.StadiumId != stadiumId)
                return Response<bool>.Fail("Schedule not found.", HttpStatusCode.NotFound);

            await scheduleRepository.DeleteAsync(schedule);
            await cache.RemoveAsync(CacheKeys.StadiumById(stadiumId));

            return Response<bool>.Success(true, "Schedule deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting schedule {ScheduleId}", scheduleId);
            return Response<bool>.Fail("Failed to delete schedule.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<AvailableSlotDTOs>>> GetAvailableSlotsAsync(Guid stadiumId, DateTime date, int slotMinutes)
    {
        try
        {
            if (slotMinutes < 15 || slotMinutes > 24 * 60)
                return Response<List<AvailableSlotDTOs>>.Fail("Slot duration must be between 15 and 1440 minutes.", HttpStatusCode.BadRequest);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<List<AvailableSlotDTOs>>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var day = DateOnly.FromDateTime(date);
            var schedules = await scheduleRepository.GetByStadiumIdAsync(stadiumId);
            var intervals = ScheduleHelper.GetOpeningIntervals(schedules, day);

            // date — местная дата; границы дня переводим в UTC
            var (dayStart, dayEnd) = ScheduleHelper.LocalDayRange(day);

            // Для полного бронирования учитываем все активные брони и блокировки всего объекта
            var bookings = await bookingRepository.GetActiveByStadiumAndRangeAsync(stadiumId, dayStart, dayEnd);
            var blocked = await blockedTimeRepository.GetOverlappingAsync(stadiumId, dayStart, dayEnd, null);

            var pricePerSlot = ScheduleHelper.ApplyDiscount(
                (stadium.VenueType == "computer_club" ? stadium.FullVenuePricePerHour ?? stadium.PricePerHour : stadium.PricePerHour)
                * slotMinutes / 60m,
                stadium.DiscountPercentage);

            var now = DateTime.UtcNow;
            var slots = new List<AvailableSlotDTOs>();

            foreach (var (open, close) in intervals)
            {
                for (var start = open; start.AddMinutes(slotMinutes) <= close; start = start.AddMinutes(slotMinutes))
                {
                    var end = start.AddMinutes(slotMinutes);

                    var isBusy = bookings.Any(b => b.StartTime < end && b.EndTime > start) ||
                                 blocked.Any(bt => bt.WorkstationId == null && bt.StartTime < end && bt.EndTime > start);

                    slots.Add(new AvailableSlotDTOs
                    {
                        StartTime = start,
                        EndTime = end,
                        IsAvailable = !isBusy && start > now,
                        Price = pricePerSlot
                    });
                }
            }

            return Response<List<AvailableSlotDTOs>>.Success(slots, "Available slots retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting available slots for stadium: {StadiumId}", stadiumId);
            return Response<List<AvailableSlotDTOs>>.Fail("Failed to retrieve available slots.", HttpStatusCode.InternalServerError);
        }
    }
}
