using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.SportTypes.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.SportTypes.Repositories;

public class SportTypeRepository(
    DataContext context,
    ILogger<SportTypeRepository> logger) : ISportTypeRepository
{
    public async Task<List<SportType>> GetAllAsync()
    {
        try
        {
            return await context.SportTypes
                .OrderBy(st => st.Name)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting all sport types");
            throw;
        }
    }

    public async Task<SportType?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.SportTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(st => st.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting sport type with id: {Id}", id);
            throw;
        }
    }

    public async Task<SportType?> GetByNameAsync(string name)
    {
        try
        {
            return await context.SportTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(st => st.Name.ToLower() == name.ToLower());
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting sport type by name: {Name}", name);
            throw;
        }
    }

    public async Task<int> CreateAsync(SportType sportType)
    {
        try
        {
            await context.SportTypes.AddAsync(sportType);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating sport type");
            throw;
        }
    }

    public async Task<int> UpdateAsync(SportType sportType)
    {
        try
        {
            context.SportTypes.Update(sportType);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating sport type with id: {Id}", sportType.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(SportType sportType)
    {
        try
        {
            context.SportTypes.Remove(sportType);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting sport type with id: {Id}", sportType.Id);
            throw;
        }
    }
}
