using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Helpers;
using Infrastructure.PlayerRatings.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.PlayerRatings.Repositories;

public class PlayerRatingRepository(
    DataContext context,
    ILogger<PlayerRatingRepository> logger) : IPlayerRatingRepository
{
    public async Task<PlayerRating> GetOrCreateAsync(string userId, string gameName)
    {
        try
        {
            // сначала ищем среди уже добавленных в контекст (один игрок может встретиться дважды за вызов)
            var rating = context.PlayerRatings.Local.FirstOrDefault(r => r.UserId == userId && r.GameName == gameName)
                         ?? await context.PlayerRatings.FirstOrDefaultAsync(r => r.UserId == userId && r.GameName == gameName);

            if (rating != null)
                return rating;

            rating = new PlayerRating
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                GameName = gameName,
                Rating = EloHelper.StartRating,
                UpdatedAt = DateTime.UtcNow
            };
            await context.PlayerRatings.AddAsync(rating);
            return rating;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting rating for {UserId} in {Game}", userId, gameName);
            throw;
        }
    }

    public async Task<List<PlayerRating>> GetByUserAsync(string userId)
    {
        try
        {
            return await context.PlayerRatings
                .Include(r => r.User)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.Rating)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting ratings for {UserId}", userId);
            throw;
        }
    }

    public async Task<List<PlayerRating>> GetTopAsync(string gameName, int top)
    {
        try
        {
            return await context.PlayerRatings
                .Include(r => r.User)
                .Where(r => r.GameName.ToLower() == gameName.ToLower() && r.User.IsActive)
                .OrderByDescending(r => r.Rating)
                .ThenByDescending(r => r.Wins)
                .Take(top)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting top ratings for {Game}", gameName);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync()
    {
        try
        {
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while saving player ratings");
            throw;
        }
    }
}
