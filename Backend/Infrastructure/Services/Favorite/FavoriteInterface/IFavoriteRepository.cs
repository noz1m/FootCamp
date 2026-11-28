using Domain.ApiResponse;
using Domain.Entities;

namespace Infrastructure.Favorites.Interfaces;

public interface IFavoriteRepository
{
    Task<List<Favorite>> GetByUserIdAsync(string userId);
    Task<PagedResponse<Favorite>> GetPagedByUserIdAsync(string userId, int pageNumber, int pageSize);
    Task<Favorite?> GetAsync(string userId, Guid stadiumId);
    Task<int> CreateAsync(Favorite favorite);
    Task<int> DeleteAsync(Favorite favorite);
}
