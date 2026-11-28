using Domain.Pagination;
using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.FavoriteDTOs;
using Domain.Entities;
using Infrastructure.Favorites.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Favorites.Services;

public class FavoriteService(
    IFavoriteRepository favoriteRepository,
    IStadiumRepository stadiumRepository,
    IHttpContextAccessor httpContextAccessor,
    ILogger<FavoriteService> logger,
    IMapper mapper) : IFavoriteService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<PagedResponse<GetFavoriteDTOs>> GetMyFavoritesAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetFavoriteDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var result = await favoriteRepository.GetPagedByUserIdAsync(userId, page.PageNumber, page.PageSize);
            var dto = mapper.Map<List<GetFavoriteDTOs>>(result.Data ?? []);
            return PagedResponse<GetFavoriteDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, "Favorites retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting favorites");
            return PagedResponse<GetFavoriteDTOs>.Fail("Failed to retrieve favorites.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> AddToFavoritesAsync(Guid stadiumId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var existing = await favoriteRepository.GetAsync(userId, stadiumId);
            if (existing != null)
                return Response<bool>.Fail("Stadium is already in favorites.", HttpStatusCode.Conflict);

            await favoriteRepository.CreateAsync(new Favorite
            {
                UserId = userId,
                StadiumId = stadiumId,
                CreatedAt = DateTime.UtcNow
            });

            return Response<bool>.Success(true, "Stadium added to favorites.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while adding stadium {StadiumId} to favorites", stadiumId);
            return Response<bool>.Fail("Failed to add to favorites.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> RemoveFromFavoritesAsync(Guid stadiumId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var favorite = await favoriteRepository.GetAsync(userId, stadiumId);
            if (favorite == null)
                return Response<bool>.Fail("Stadium is not in favorites.", HttpStatusCode.NotFound);

            await favoriteRepository.DeleteAsync(favorite);
            return Response<bool>.Success(true, "Stadium removed from favorites.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while removing stadium {StadiumId} from favorites", stadiumId);
            return Response<bool>.Fail("Failed to remove from favorites.", HttpStatusCode.InternalServerError);
        }
    }
}
