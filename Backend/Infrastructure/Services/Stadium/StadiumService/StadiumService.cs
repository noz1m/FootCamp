using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.StadiumDTOs;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.Helpers;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.SportTypes.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Stadiums.Services;

public class StadiumService(
    IStadiumRepository stadiumRepository,
    ISportTypeRepository sportTypeRepository,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<StadiumService> logger,
    IMapper mapper) : IStadiumService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<PagedResponse<GetStadiumDTOs>> GetAllStadiumsAsync(StadiumFilter filter)
    {
        // Пользователи видят только одобренные администратором и активные стадионы
        filter.IsActive = true;
        filter.IsApproved = true;
        return await GetStadiumsPagedAsync(filter);
    }

    public async Task<PagedResponse<GetStadiumDTOs>> GetAllStadiumsForAdminAsync(StadiumFilter filter)
    {
        return await GetStadiumsPagedAsync(filter);
    }

    private async Task<PagedResponse<GetStadiumDTOs>> GetStadiumsPagedAsync(StadiumFilter filter)
    {
        try
        {
            if (filter.AvailableFrom != null) filter.AvailableFrom = ScheduleHelper.ToUtc(filter.AvailableFrom.Value);
            if (filter.AvailableTo != null) filter.AvailableTo = ScheduleHelper.ToUtc(filter.AvailableTo.Value);
            if (filter.CreatedFrom != null) filter.CreatedFrom = ScheduleHelper.ToUtc(filter.CreatedFrom.Value);
            if (filter.CreatedTo != null) filter.CreatedTo = ScheduleHelper.ToUtc(filter.CreatedTo.Value);

            if (filter.AvailableFrom != null && filter.AvailableTo != null && filter.AvailableFrom >= filter.AvailableTo)
                return PagedResponse<GetStadiumDTOs>.Fail("AvailableTo must be after AvailableFrom.", HttpStatusCode.BadRequest);

            var result = await stadiumRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetStadiumDTOs>>(result.Data ?? []);

            // Расстояние от пользователя (для карты и сортировки)
            if (filter.Latitude != null && filter.Longitude != null)
            {
                foreach (var item in dto)
                {
                    var dLat = (item.Latitude - filter.Latitude.Value) * 111.32;
                    var dLng = (item.Longitude - filter.Longitude.Value) * 111.32 * Math.Cos(filter.Latitude.Value * Math.PI / 180);
                    item.DistanceKm = Math.Round(Math.Sqrt(dLat * dLat + dLng * dLng), 2);
                }
            }

            return PagedResponse<GetStadiumDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Stadiums retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting stadiums");
            return PagedResponse<GetStadiumDTOs>.Fail("Failed to retrieve stadiums.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetStadiumDTOs>> GetStadiumByIdAsync(Guid id)
    {
        try
        {
            var dto = await cache.GetAsync<GetStadiumDTOs>(CacheKeys.StadiumById(id));
            if (dto != null)
            {
                logger.LogInformation("Stadium {Id} retrieved from cache.", id);
            }
            else
            {
                var stadium = await stadiumRepository.GetByIdAsync(id);
                if (stadium == null)
                    return Response<GetStadiumDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

                dto = mapper.Map<GetStadiumDTOs>(stadium);
                await cache.SetAsync(CacheKeys.StadiumById(id), dto, TimeSpan.FromHours(1));
            }

            // Неодобренные или деактивированные стадионы видят только владелец и админ
            if (!dto.IsApproved || !dto.IsActive)
            {
                var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
                if (!isAdmin && dto.OwnerId != GetCurrentUserId())
                    return Response<GetStadiumDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);
            }

            return Response<GetStadiumDTOs>.Success(dto, "Stadium retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting stadium with id: {Id}", id);
            return Response<GetStadiumDTOs>.Fail("Failed to retrieve stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<GetStadiumDTOs>>> GetMyStadiumsAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<List<GetStadiumDTOs>>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var cacheKey = CacheKeys.OwnerStadiums(userId);
            var cached = await cache.GetAsync<List<GetStadiumDTOs>>(cacheKey);
            if (cached != null)
            {
                logger.LogInformation("Owner stadiums retrieved from cache for user {UserId}.", userId);
                return Response<List<GetStadiumDTOs>>.Success(cached, "Your stadiums retrieved successfully.");
            }

            var stadiums = await stadiumRepository.GetByOwnerIdAsync(userId);
            var dto = mapper.Map<List<GetStadiumDTOs>>(stadiums);

            await cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(30));

            return Response<List<GetStadiumDTOs>>.Success(dto, "Your stadiums retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting owner stadiums");
            return Response<List<GetStadiumDTOs>>.Fail("Failed to retrieve stadiums.", HttpStatusCode.InternalServerError);
        }
    }

    // Короткие варианты поиска — обёртки над постраничным GET /stadiums (только активные и одобренные)
    public Task<PagedResponse<GetStadiumDTOs>> SearchStadiumsAsync(string searchTerm, ValidFilter page) =>
        GetAllStadiumsAsync(new StadiumFilter { Search = searchTerm, PageNumber = page.PageNumber, PageSize = page.PageSize });

    public async Task<PagedResponse<GetStadiumDTOs>> GetAvailableStadiumsAsync(DateTime startTime, DateTime endTime, ValidFilter page)
    {
        if (startTime >= endTime)
            return PagedResponse<GetStadiumDTOs>.Fail("End time must be after start time.", HttpStatusCode.BadRequest);

        return await GetAllStadiumsAsync(new StadiumFilter
        {
            AvailableFrom = startTime,
            AvailableTo = endTime,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        });
    }

    public Task<PagedResponse<GetStadiumDTOs>> GetStadiumsByLocationAsync(string location, ValidFilter page) =>
        GetAllStadiumsAsync(new StadiumFilter { Location = location, PageNumber = page.PageNumber, PageSize = page.PageSize });

    public async Task<PagedResponse<GetStadiumDTOs>> GetStadiumsByPriceRangeAsync(decimal minPrice, decimal maxPrice, ValidFilter page)
    {
        if (minPrice < 0 || maxPrice < minPrice)
            return PagedResponse<GetStadiumDTOs>.Fail("Invalid price range.", HttpStatusCode.BadRequest);

        return await GetAllStadiumsAsync(new StadiumFilter
        {
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        });
    }

    public async Task<Response<GetStadiumDTOs>> CreateStadiumAsync(CreateStadiumDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetStadiumDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (dto.SportTypeId != null && await sportTypeRepository.GetByIdAsync(dto.SportTypeId.Value) == null)
                return Response<GetStadiumDTOs>.Fail("Sport type not found.", HttpStatusCode.BadRequest);

            var stadium = mapper.Map<Stadium>(dto);
            stadium.Id = Guid.NewGuid();
            stadium.OwnerId = userId;
            stadium.VenueType = "stadium";
            stadium.IsActive = true;
            stadium.IsApproved = false; // новый стадион ожидает модерации администратором
            stadium.CreatedAt = DateTime.UtcNow;

            await stadiumRepository.CreateAsync(stadium);

            await cache.RemoveAsync(CacheKeys.AllStadiums);
            await cache.RemoveAsync(CacheKeys.OwnerStadiums(userId));

            var result = await stadiumRepository.GetByIdAsync(stadium.Id);
            var resultDto = mapper.MapOrDefault<GetStadiumDTOs>(result);
            return Response<GetStadiumDTOs>.Success(resultDto, "Stadium created successfully and is awaiting admin approval.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating stadium");
            return Response<GetStadiumDTOs>.Fail("Failed to create stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetStadiumDTOs>> UpdateStadiumAsync(Guid id, UpdateStadiumDTOs dto)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(id);
            if (stadium == null)
                return Response<GetStadiumDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetStadiumDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (stadium.OwnerId != userId)
                return Response<GetStadiumDTOs>.Fail("You are not authorized to update this stadium.", HttpStatusCode.Forbidden);

            if (dto.PricePerHour != null && dto.PricePerHour <= 0)
                return Response<GetStadiumDTOs>.Fail("Price must be greater than 0.", HttpStatusCode.BadRequest);

            if (dto.DiscountPercentage is < 0 or > 100 || dto.RefundPercentage is < 0 or > 100)
                return Response<GetStadiumDTOs>.Fail("Percentages must be between 0 and 100.", HttpStatusCode.BadRequest);

            if (dto.FreeCancellationHours is < 0)
                return Response<GetStadiumDTOs>.Fail("Free cancellation hours must be 0 or greater.", HttpStatusCode.BadRequest);

            if (dto.SportTypeId != null && await sportTypeRepository.GetByIdAsync(dto.SportTypeId.Value) == null)
                return Response<GetStadiumDTOs>.Fail("Sport type not found.", HttpStatusCode.BadRequest);

            mapper.Map(dto, stadium);
            await stadiumRepository.UpdateAsync(stadium);

            await cache.RemoveAsync(CacheKeys.StadiumById(id));
            await cache.RemoveAsync(CacheKeys.AllStadiums);
            await cache.RemoveAsync(CacheKeys.OwnerStadiums(userId));

            var result = await stadiumRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetStadiumDTOs>(result);
            return Response<GetStadiumDTOs>.Success(resultDto, "Stadium updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating stadium with id: {Id}", id);
            return Response<GetStadiumDTOs>.Fail("Failed to update stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteStadiumAsync(Guid id)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(id);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (stadium.OwnerId != userId && !isAdmin)
                return Response<bool>.Fail("You are not authorized to delete this stadium.", HttpStatusCode.Forbidden);

            // Бронирования связаны со стадионом (Restrict) — стадион с историей не удаляем, а снимаем с публикации
            if (await stadiumRepository.HasBookingsAsync(id))
            {
                stadium.IsActive = false;
                stadium.IsApproved = false;
                await stadiumRepository.UpdateAsync(stadium);

                await cache.RemoveAsync(CacheKeys.StadiumById(id));
                await cache.RemoveAsync(CacheKeys.AllStadiums);
                await cache.RemoveAsync(CacheKeys.OwnerStadiums(stadium.OwnerId));

                return Response<bool>.Success(true, "Stadium has booking history, so it was deactivated and hidden instead of being deleted.");
            }

            await stadiumRepository.DeleteAsync(stadium);

            await cache.RemoveAsync(CacheKeys.StadiumById(id));
            await cache.RemoveAsync(CacheKeys.AllStadiums);
            await cache.RemoveAsync(CacheKeys.OwnerStadiums(stadium.OwnerId));
            await cache.RemoveAsync(CacheKeys.StadiumReviews(id));

            return Response<bool>.Success(true, "Stadium deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting stadium with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ActivateStadiumAsync(Guid id)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(id);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            stadium.IsActive = true;
            await stadiumRepository.UpdateAsync(stadium);

            await cache.RemoveAsync(CacheKeys.StadiumById(id));
            await cache.RemoveAsync(CacheKeys.AllStadiums);

            return Response<bool>.Success(true, "Stadium activated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while activating stadium with id: {Id}", id);
            return Response<bool>.Fail("Failed to activate stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeactivateStadiumAsync(Guid id)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(id);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (stadium.OwnerId != userId)
                return Response<bool>.Fail("You are not authorized to deactivate this stadium.", HttpStatusCode.Forbidden);

            stadium.IsActive = false;
            await stadiumRepository.UpdateAsync(stadium);

            await cache.RemoveAsync(CacheKeys.StadiumById(id));
            await cache.RemoveAsync(CacheKeys.AllStadiums);
            await cache.RemoveAsync(CacheKeys.OwnerStadiums(userId));

            return Response<bool>.Success(true, "Stadium deactivated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deactivating stadium with id: {Id}", id);
            return Response<bool>.Fail("Failed to deactivate stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ApproveStadiumAsync(Guid id)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(id);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.IsApproved)
                return Response<bool>.Fail("Stadium is already approved.", HttpStatusCode.BadRequest);

            stadium.IsApproved = true;
            stadium.IsActive = true;
            stadium.ModerationComment = null;
            await stadiumRepository.UpdateAsync(stadium);

            await cache.RemoveAsync(CacheKeys.StadiumById(id));
            await cache.RemoveAsync(CacheKeys.AllStadiums);
            await cache.RemoveAsync(CacheKeys.OwnerStadiums(stadium.OwnerId));

            await notificationService.NotifyAsync(stadium.OwnerId, "stadium_moderation",
                "Venue approved", $"Your venue '{stadium.Name}' has been approved and is now visible to users.");

            return Response<bool>.Success(true, "Stadium approved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while approving stadium with id: {Id}", id);
            return Response<bool>.Fail("Failed to approve stadium.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> RejectStadiumAsync(Guid id, string? reason)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(id);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            stadium.IsApproved = false;
            stadium.ModerationComment = reason;
            await stadiumRepository.UpdateAsync(stadium);

            await cache.RemoveAsync(CacheKeys.StadiumById(id));
            await cache.RemoveAsync(CacheKeys.AllStadiums);
            await cache.RemoveAsync(CacheKeys.OwnerStadiums(stadium.OwnerId));

            await notificationService.NotifyAsync(stadium.OwnerId, "stadium_moderation",
                "Venue rejected",
                $"Your venue '{stadium.Name}' was rejected by moderation." +
                (string.IsNullOrEmpty(reason) ? string.Empty : $" Reason: {reason}"));

            return Response<bool>.Success(true, "Stadium rejected successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while rejecting stadium with id: {Id}", id);
            return Response<bool>.Fail("Failed to reject stadium.", HttpStatusCode.InternalServerError);
        }
    }
}
