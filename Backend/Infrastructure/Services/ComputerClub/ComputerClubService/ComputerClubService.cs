using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.ComputerClubDTOs;
using Domain.Entities;
using Domain.Filter;
using Infrastructure.ComputerClubs.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.SportTypes.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.ComputerClubs.Services;

public class ComputerClubService(
    IStadiumRepository stadiumRepository,
    ISportTypeRepository sportTypeRepository,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<ComputerClubService> logger,
    IMapper mapper) : IComputerClubService
{
    private const string VenueType = "computer_club";

    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task InvalidateCacheAsync(Guid id, string ownerId)
    {
        await cache.RemoveAsync(CacheKeys.StadiumById(id));
        await cache.RemoveAsync(CacheKeys.AllStadiums);
        await cache.RemoveAsync(CacheKeys.OwnerStadiums(ownerId));
    }

    public async Task<PagedResponse<GetComputerClubDTOs>> GetClubsAsync(StadiumFilter filter)
    {
        try
        {
            filter.VenueType = VenueType;
            filter.IsActive = true;
            filter.IsApproved = true;

            if (filter.AvailableFrom != null) filter.AvailableFrom = ScheduleHelper.ToUtc(filter.AvailableFrom.Value);
            if (filter.AvailableTo != null) filter.AvailableTo = ScheduleHelper.ToUtc(filter.AvailableTo.Value);

            var result = await stadiumRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetComputerClubDTOs>>(result.Data ?? []);

            return PagedResponse<GetComputerClubDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Computer clubs retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting computer clubs");
            return PagedResponse<GetComputerClubDTOs>.Fail("Failed to retrieve computer clubs.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetComputerClubDTOs>> GetClubByIdAsync(Guid id)
    {
        try
        {
            var club = await stadiumRepository.GetByIdAsync(id);
            if (club == null || club.VenueType != VenueType)
                return Response<GetComputerClubDTOs>.Fail("Computer club not found.", HttpStatusCode.NotFound);

            // Неодобренные или деактивированные клубы видят только владелец и админ
            if (!club.IsApproved || !club.IsActive)
            {
                var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
                if (!isAdmin && club.OwnerId != GetCurrentUserId())
                    return Response<GetComputerClubDTOs>.Fail("Computer club not found.", HttpStatusCode.NotFound);
            }

            var dto = mapper.Map<GetComputerClubDTOs>(club);
            return Response<GetComputerClubDTOs>.Success(dto, "Computer club retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting computer club with id: {Id}", id);
            return Response<GetComputerClubDTOs>.Fail("Failed to retrieve computer club.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetComputerClubDTOs>> CreateClubAsync(CreateComputerClubDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetComputerClubDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var cybersport = await sportTypeRepository.GetByNameAsync("cybersport");

            var club = mapper.Map<Stadium>(dto);
            club.Id = Guid.NewGuid();
            club.OwnerId = userId;
            club.VenueType = VenueType;
            club.SportTypeId = cybersport?.Id;
            club.Capacity = dto.TotalPCs;
            club.IsActive = true;
            club.IsApproved = false; // ожидает модерации
            club.CreatedAt = DateTime.UtcNow;
            club.ComputerClubSpec = new ComputerClubSpec
            {
                Id = Guid.NewGuid(),
                StadiumId = club.Id,
                TotalPCs = dto.TotalPCs,
                VIPZoneAvailable = dto.VIPZoneAvailable,
                ConsoleZoneAvailable = dto.ConsoleZoneAvailable,
                CreatedAt = DateTime.UtcNow
            };

            await stadiumRepository.CreateAsync(club);
            await InvalidateCacheAsync(club.Id, userId);

            var result = await stadiumRepository.GetByIdAsync(club.Id);
            var resultDto = mapper.Map<GetComputerClubDTOs>(result!); // запись только что создана
            return Response<GetComputerClubDTOs>.Created(resultDto, "Computer club created successfully and is awaiting admin approval.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating computer club");
            return Response<GetComputerClubDTOs>.Fail("Failed to create computer club.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetComputerClubDTOs>> UpdateClubAsync(Guid id, UpdateComputerClubDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetComputerClubDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var club = await stadiumRepository.GetByIdAsync(id);
            if (club == null || club.VenueType != VenueType)
                return Response<GetComputerClubDTOs>.Fail("Computer club not found.", HttpStatusCode.NotFound);

            if (club.OwnerId != userId)
                return Response<GetComputerClubDTOs>.Fail("You are not authorized to update this club.", HttpStatusCode.Forbidden);

            if (dto.PricePerHour is <= 0 || dto.FullVenuePricePerHour is <= 0)
                return Response<GetComputerClubDTOs>.Fail("Prices must be greater than 0.", HttpStatusCode.BadRequest);

            if (dto.DiscountPercentage is < 0 or > 100 || dto.RefundPercentage is < 0 or > 100)
                return Response<GetComputerClubDTOs>.Fail("Percentages must be between 0 and 100.", HttpStatusCode.BadRequest);

            if (dto.TotalPCs is < 1)
                return Response<GetComputerClubDTOs>.Fail("Total PCs must be 1 or greater.", HttpStatusCode.BadRequest);

            mapper.Map(dto, club);

            // Id не задаём — при Update() EF пометит запись как новую (Added) и сгенерирует ключ
            club.ComputerClubSpec ??= new ComputerClubSpec
            {
                StadiumId = club.Id,
                CreatedAt = DateTime.UtcNow
            };

            if (dto.TotalPCs != null)
            {
                club.ComputerClubSpec.TotalPCs = dto.TotalPCs.Value;
                club.Capacity = dto.TotalPCs.Value;
            }

            if (dto.VIPZoneAvailable != null) club.ComputerClubSpec.VIPZoneAvailable = dto.VIPZoneAvailable.Value;
            if (dto.ConsoleZoneAvailable != null) club.ComputerClubSpec.ConsoleZoneAvailable = dto.ConsoleZoneAvailable.Value;

            await stadiumRepository.UpdateAsync(club);
            await InvalidateCacheAsync(id, userId);

            var result = await stadiumRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetComputerClubDTOs>(result);
            return Response<GetComputerClubDTOs>.Success(resultDto, "Computer club updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating computer club with id: {Id}", id);
            return Response<GetComputerClubDTOs>.Fail("Failed to update computer club.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteClubAsync(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var club = await stadiumRepository.GetByIdAsync(id);
            if (club == null || club.VenueType != VenueType)
                return Response<bool>.Fail("Computer club not found.", HttpStatusCode.NotFound);

            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (club.OwnerId != userId && !isAdmin)
                return Response<bool>.Fail("You are not authorized to delete this club.", HttpStatusCode.Forbidden);

            if (await stadiumRepository.HasBookingsAsync(id))
            {
                club.IsActive = false;
                club.IsApproved = false;
                await stadiumRepository.UpdateAsync(club);
                await InvalidateCacheAsync(id, club.OwnerId);

                return Response<bool>.Success(true, "Club has booking history, so it was deactivated and hidden instead of being deleted.");
            }

            await stadiumRepository.DeleteAsync(club);
            await InvalidateCacheAsync(id, club.OwnerId);

            return Response<bool>.Success(true, "Computer club deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting computer club with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete computer club.", HttpStatusCode.InternalServerError);
        }
    }
}
