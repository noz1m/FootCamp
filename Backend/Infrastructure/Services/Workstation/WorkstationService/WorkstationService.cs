using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.WorkstationDTOs;
using Domain.Entities;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Workstations.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Workstations.Services;

public class WorkstationService(
    IWorkstationRepository workstationRepository,
    IStadiumRepository stadiumRepository,
    IBookingRepository bookingRepository,
    IBlockedTimeRepository blockedTimeRepository,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<WorkstationService> logger,
    IMapper mapper) : IWorkstationService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Проверка: клуб существует, это компьютерный клуб и текущий пользователь — владелец
    private async Task<(Stadium? Club, string? Error, HttpStatusCode Status)> GetOwnedClubAsync(Guid clubId)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return (null, "User not found in claims.", HttpStatusCode.Unauthorized);

        var club = await stadiumRepository.GetByIdAsync(clubId);
        if (club == null || club.VenueType != "computer_club")
            return (null, "Computer club not found.", HttpStatusCode.NotFound);

        if (club.OwnerId != userId)
            return (null, "You are not authorized to manage this club.", HttpStatusCode.Forbidden);

        return (club, null, HttpStatusCode.OK);
    }

    public async Task<Response<List<GetWorkstationDTOs>>> GetWorkstationsAsync(Guid clubId, string? workstationType)
    {
        try
        {
            var workstations = await workstationRepository.GetByClubIdAsync(clubId, workstationType);
            var dto = mapper.Map<List<GetWorkstationDTOs>>(workstations);
            return Response<List<GetWorkstationDTOs>>.Success(dto, "Workstations retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting workstations for club: {ClubId}", clubId);
            return Response<List<GetWorkstationDTOs>>.Fail("Failed to retrieve workstations.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetWorkstationDTOs>> CreateWorkstationAsync(Guid clubId, CreateWorkstationDTOs dto)
    {
        try
        {
            var (_, error, status) = await GetOwnedClubAsync(clubId);
            if (error != null)
                return Response<GetWorkstationDTOs>.Fail(error, status);

            if (await workstationRepository.NumberExistsAsync(clubId, dto.WorkstationNumber))
                return Response<GetWorkstationDTOs>.Fail($"Workstation #{dto.WorkstationNumber} already exists in this club.", HttpStatusCode.Conflict);

            var workstation = mapper.Map<PCWorkstation>(dto);
            workstation.Id = Guid.NewGuid();
            workstation.ClubId = clubId;
            workstation.WorkstationType = dto.WorkstationType.ToLower();
            workstation.CreatedAt = DateTime.UtcNow;

            await workstationRepository.CreateAsync(workstation);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            var resultDto = mapper.Map<GetWorkstationDTOs>(workstation);
            return Response<GetWorkstationDTOs>.Created(resultDto, "Workstation created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating workstation for club: {ClubId}", clubId);
            return Response<GetWorkstationDTOs>.Fail("Failed to create workstation.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetWorkstationDTOs>> UpdateWorkstationAsync(Guid clubId, Guid workstationId, UpdateWorkstationDTOs dto)
    {
        try
        {
            var (_, error, status) = await GetOwnedClubAsync(clubId);
            if (error != null)
                return Response<GetWorkstationDTOs>.Fail(error, status);

            var workstation = await workstationRepository.GetByIdAsync(workstationId);
            if (workstation == null || workstation.ClubId != clubId)
                return Response<GetWorkstationDTOs>.Fail("Workstation not found.", HttpStatusCode.NotFound);

            if (dto.WorkstationType != null && !new[] { "standard", "vip", "console" }.Contains(dto.WorkstationType.ToLower()))
                return Response<GetWorkstationDTOs>.Fail("Workstation type must be: standard, vip or console.", HttpStatusCode.BadRequest);

            if (dto.PricePerHour != null && dto.PricePerHour <= 0)
                return Response<GetWorkstationDTOs>.Fail("Price must be greater than 0.", HttpStatusCode.BadRequest);

            if (dto.WorkstationNumber != null &&
                await workstationRepository.NumberExistsAsync(clubId, dto.WorkstationNumber.Value, workstationId))
                return Response<GetWorkstationDTOs>.Fail($"Workstation #{dto.WorkstationNumber} already exists in this club.", HttpStatusCode.Conflict);

            mapper.Map(dto, workstation);
            workstation.WorkstationType = workstation.WorkstationType.ToLower();
            await workstationRepository.UpdateAsync(workstation);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            var resultDto = mapper.Map<GetWorkstationDTOs>(workstation);
            return Response<GetWorkstationDTOs>.Success(resultDto, "Workstation updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating workstation {WorkstationId}", workstationId);
            return Response<GetWorkstationDTOs>.Fail("Failed to update workstation.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteWorkstationAsync(Guid clubId, Guid workstationId)
    {
        try
        {
            var (_, error, status) = await GetOwnedClubAsync(clubId);
            if (error != null)
                return Response<bool>.Fail(error, status);

            var workstation = await workstationRepository.GetByIdAsync(workstationId);
            if (workstation == null || workstation.ClubId != clubId)
                return Response<bool>.Fail("Workstation not found.", HttpStatusCode.NotFound);

            if (await workstationRepository.HasActiveBookingsAsync(workstationId))
                return Response<bool>.Fail("Workstation has active bookings. Mark it as unavailable instead.", HttpStatusCode.Conflict);

            await workstationRepository.DeleteAsync(workstation);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            return Response<bool>.Success(true, "Workstation deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting workstation {WorkstationId}", workstationId);
            return Response<bool>.Fail("Failed to delete workstation. It may have booking history — mark it as unavailable instead.",
                HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<WorkstationAvailabilityDTOs>>> GetAvailabilityAsync(Guid clubId, DateTime startTime, DateTime endTime, string? workstationType)
    {
        try
        {
            startTime = ScheduleHelper.ToUtc(startTime);
            endTime = ScheduleHelper.ToUtc(endTime);

            if (startTime >= endTime)
                return Response<List<WorkstationAvailabilityDTOs>>.Fail("End time must be after start time.", HttpStatusCode.BadRequest);

            var club = await stadiumRepository.GetByIdAsync(clubId);
            if (club == null || club.VenueType != "computer_club")
                return Response<List<WorkstationAvailabilityDTOs>>.Fail("Computer club not found.", HttpStatusCode.NotFound);

            var workstations = await workstationRepository.GetByClubIdAsync(clubId, workstationType);
            var statuses = await BuildAvailabilityAsync(clubId, workstations, startTime, endTime);

            return Response<List<WorkstationAvailabilityDTOs>>.Success(statuses, "Workstation availability retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting workstation availability for club: {ClubId}", clubId);
            return Response<List<WorkstationAvailabilityDTOs>>.Fail("Failed to retrieve availability.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<ClubLayoutDTOs>> GetLayoutAsync(Guid clubId, DateTime? startTime, DateTime? endTime)
    {
        try
        {
            var club = await stadiumRepository.GetByIdAsync(clubId);
            if (club == null || club.VenueType != "computer_club")
                return Response<ClubLayoutDTOs>.Fail("Computer club not found.", HttpStatusCode.NotFound);

            // По умолчанию показываем текущую загрузку зала (ближайший час)
            var start = startTime != null ? ScheduleHelper.ToUtc(startTime.Value) : DateTime.UtcNow;
            var end = endTime != null ? ScheduleHelper.ToUtc(endTime.Value) : start.AddHours(1);

            if (start >= end)
                return Response<ClubLayoutDTOs>.Fail("End time must be after start time.", HttpStatusCode.BadRequest);

            var workstations = await workstationRepository.GetByClubIdAsync(clubId);
            var statuses = await BuildAvailabilityAsync(clubId, workstations, start, end);

            var layout = new ClubLayoutDTOs
            {
                ClubId = club.Id,
                ClubName = club.Name,
                TotalPCs = workstations.Count,
                Width = workstations.Count == 0 ? 0 : workstations.Max(w => w.PositionX) + 1,
                Height = workstations.Count == 0 ? 0 : workstations.Max(w => w.PositionY) + 1,
                Workstations = statuses
            };

            return Response<ClubLayoutDTOs>.Success(layout, "Club layout retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting layout for club: {ClubId}", clubId);
            return Response<ClubLayoutDTOs>.Fail("Failed to retrieve club layout.", HttpStatusCode.InternalServerError);
        }
    }

    private async Task<List<WorkstationAvailabilityDTOs>> BuildAvailabilityAsync(
        Guid clubId, List<PCWorkstation> workstations, DateTime startTime, DateTime endTime)
    {
        var bookings = await bookingRepository.GetActiveByStadiumAndRangeAsync(clubId, startTime, endTime);
        var blocked = await blockedTimeRepository.GetOverlappingAsync(
            clubId, startTime, endTime, workstations.Select(w => w.Id).ToList());

        var fullVenueBooked = bookings.Any(b => b.BookingType == "full_venue");
        var busyIds = bookings
            .SelectMany(b => b.BookingPCs.Select(bp => bp.WorkstationId))
            .ToHashSet();
        var clubBlocked = blocked.Any(bt => bt.WorkstationId == null);
        var blockedIds = blocked
            .Where(bt => bt.WorkstationId != null)
            .Select(bt => bt.WorkstationId!.Value)
            .ToHashSet();

        return workstations.Select(w => new WorkstationAvailabilityDTOs
        {
            WorkstationId = w.Id,
            WorkstationNumber = w.WorkstationNumber,
            WorkstationType = w.WorkstationType,
            PricePerHour = w.PricePerHour,
            PositionX = w.PositionX,
            PositionY = w.PositionY,
            Status = !w.IsAvailable ? "unavailable"
                : clubBlocked || blockedIds.Contains(w.Id) ? "blocked"
                : fullVenueBooked || busyIds.Contains(w.Id) ? "busy"
                : "free"
        }).ToList();
    }
}
