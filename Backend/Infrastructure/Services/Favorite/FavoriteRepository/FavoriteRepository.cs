using Domain.ApiResponse;
using Domain.Pagination;
using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Favorites.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Favorites.Repositories;

public class FavoriteRepository(
    DataContext context,
    ILogger<FavoriteRepository> logger) : IFavoriteRepository
{
    public async Task<PagedResponse<Favorite>> GetPagedByUserIdAsync(string userId, int pageNumber, int pageSize)
    {
        try
        {
            var query = context.Favorites
                .Include(f => f.Stadium)
                    .ThenInclude(s => s.Photos)
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .ThenBy(f => f.StadiumId);

            return await new Pagination<Favorite>().GetPagedAsync(query, pageNumber, pageSize);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting favorites for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<List<Favorite>> GetByUserIdAsync(string userId)
    {
        try
        {
            return await context.Favorites
                .Include(f => f.Stadium)
                    .ThenInclude(s => s.Photos)
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting favorites for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<Favorite?> GetAsync(string userId, Guid stadiumId)
    {
        try
        {
            return await context.Favorites
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.UserId == userId && f.StadiumId == stadiumId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting favorite for user {UserId}, stadium {StadiumId}", userId, stadiumId);
            throw;
        }
    }

    public async Task<int> CreateAsync(Favorite favorite)
    {
        try
        {
            await context.Favorites.AddAsync(favorite);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while adding favorite");
            throw;
        }
    }

    public async Task<int> DeleteAsync(Favorite favorite)
    {
        try
        {
            context.Favorites.Remove(favorite);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while removing favorite");
            throw;
        }
    }
}
