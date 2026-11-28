using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.FavoriteDTOs;

namespace Infrastructure.Favorites.Interfaces;

public interface IFavoriteService
{
    Task<PagedResponse<GetFavoriteDTOs>> GetMyFavoritesAsync(ValidFilter page);
    Task<Response<bool>> AddToFavoritesAsync(Guid stadiumId);
    Task<Response<bool>> RemoveFromFavoritesAsync(Guid stadiumId);
}
