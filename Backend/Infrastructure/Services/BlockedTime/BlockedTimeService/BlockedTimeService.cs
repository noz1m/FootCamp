using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.BlockedTimeDTOs;
using Domain.Entities;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Workstations.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.BlockedTimes.Services;

public class BlockedTimeService(
    IBlockedTimeRepository blockedTimeRepository,
    IStadiumRepository stadiumRepository,
    IWorkstationRepository workstationRepository,
    IHttpContextAccessor httpContextAccessor,
    ILogger<BlockedTimeService> logger,
    IMapper mapper) : IBlockedTimeService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<Response<List<GetBlockedTimeDTOs>>> GetBlockedTimesAsync(Guid stadiumId, DateTime? from, DateTime? to)
    {
        try
        {
            var blockedTimes = await blockedTimeRepository.GetByStadiumIdAsync(
                stadiumId,
                from != null ? ScheduleHelper.ToUtc(from.Value) : null,
                to != null ? ScheduleHelper.ToUtc(to.Value) : null);

            var dto = mapper.Map<List<GetBlockedTimeDTOs>>(blockedTimes);
            return Response<List<GetBlockedTimeDTOs>>.Success(dto, "Blocked times retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting blocked times for stadium: {StadiumId}", stadiumId);
            return Response<List<GetBlockedTimeDTOs>>.Fail("Failed to retrieve blocked times.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetBlockedTimeDTOs>> CreateBlockedTimeAsync(Guid stadiumId, CreateBlockedTimeDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetBlockedTimeDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<GetBlockedTimeDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != userId)
                return Response<GetBlockedTimeDTOs>.Fail("You are not authorized to block time for this stadium.", HttpStatusCode.Forbidden);

            var startTime = ScheduleHelper.ToUtc(dto.StartTime);
            var endTime = ScheduleHelper.ToUtc(dto.EndTime);

            if (startTime >= endTime)
                return Response<GetBlockedTimeDTOs>.Fail("End time must be after start time.", HttpStatusCode.BadRequest);

            if (dto.WorkstationId != null)
            {
                var workstation = await workstationRepository.GetByIdAsync(dto.WorkstationId.Value);
                if (workstation == null || workstation.ClubId != stadiumId)
                    return Response<GetBlockedTimeDTOs>.Fail("Workstation not found in this club.", HttpStatusCode.NotFound);
            }

            var blockedTime = new BlockedTime
            {
                Id = Guid.NewGuid(),
                StadiumId = stadiumId,
                WorkstationId = dto.WorkstationId,
                StartTime = startTime,
                EndTime = endTime,
                Reason = dto.Reason,
                CreatedAt = DateTime.UtcNow
            };

            await blockedTimeRepository.CreateAsync(blockedTime);

            var resultDto = mapper.Map<GetBlockedTimeDTOs>(blockedTime);
            return Response<GetBlockedTimeDTOs>.Created(resultDto, "Time blocked successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while blocking time for stadium: {StadiumId}", stadiumId);
            return Response<GetBlockedTimeDTOs>.Fail("Failed to block time.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteBlockedTimeAsync(Guid stadiumId, Guid blockedTimeId)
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
                return Response<bool>.Fail("You are not authorized to manage this stadium.", HttpStatusCode.Forbidden);

            var blockedTime = await blockedTimeRepository.GetByIdAsync(blockedTimeId);
            if (blockedTime == null || blockedTime.StadiumId != stadiumId)
                return Response<bool>.Fail("Blocked time not found.", HttpStatusCode.NotFound);

            await blockedTimeRepository.DeleteAsync(blockedTime);
            return Response<bool>.Success(true, "Blocked time removed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting blocked time {BlockedTimeId}", blockedTimeId);
            return Response<bool>.Fail("Failed to remove blocked time.", HttpStatusCode.InternalServerError);
        }
    }
}
