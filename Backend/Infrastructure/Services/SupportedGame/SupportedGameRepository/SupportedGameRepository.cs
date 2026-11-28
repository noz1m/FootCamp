using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.SupportedGames.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.SupportedGames.Repositories;

public class SupportedGameRepository(
    DataContext context,
    ILogger<SupportedGameRepository> logger) : ISupportedGameRepository
{
    public async Task<List<SupportedGame>> GetByClubIdAsync(Guid clubId)
    {
        try
        {
            return await context.SupportedGames
                .Where(g => g.ClubId == clubId)
                .OrderBy(g => g.GameName)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting games for clubId: {ClubId}", clubId);
            throw;
        }
    }

    public async Task<SupportedGame?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.SupportedGames
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting game with id: {Id}", id);
            throw;
        }
    }

    public async Task<SupportedGame?> GetByNameAsync(Guid clubId, string gameName)
    {
        try
        {
            return await context.SupportedGames
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.ClubId == clubId && g.GameName.ToLower() == gameName.ToLower());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting game {GameName} for clubId: {ClubId}", gameName, clubId);
            throw;
        }
    }

    public async Task<int> CreateAsync(SupportedGame game)
    {
        try
        {
            await context.SupportedGames.AddAsync(game);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating game");
            throw;
        }
    }

    public async Task<int> UpdateAsync(SupportedGame game)
    {
        try
        {
            context.SupportedGames.Update(game);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating game with id: {Id}", game.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(SupportedGame game)
    {
        try
        {
            context.SupportedGames.Remove(game);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting game with id: {Id}", game.Id);
            throw;
        }
    }
}
