using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.StadiumAmenities.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.StadiumAmenities.Repositories;

public class StadiumAmenityRepository(
    DataContext context,
    ILogger<StadiumAmenityRepository> logger) : IStadiumAmenityRepository
{
    public async Task<List<StadiumAmenity>> GetByStadiumIdAsync(Guid stadiumId)
    {
        try
        {
            return await context.StadiumAmenities
                .Where(sa => sa.StadiumId == stadiumId)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting amenities for stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<List<StadiumAmenity>> GetByIdsAsync(Guid stadiumId, List<Guid> ids)
    {
        try
        {
            return await context.StadiumAmenities
                .Where(sa => sa.StadiumId == stadiumId && ids.Contains(sa.Id))
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting amenities by ids for stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<StadiumAmenity?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.StadiumAmenities
                .AsNoTracking()
                .FirstOrDefaultAsync(sa => sa.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting amenity with id: {Id}", id);
            throw;
        }
    }

    public async Task<int> CreateAsync(StadiumAmenity amenity)
    {
        try
        {
            await context.StadiumAmenities.AddAsync(amenity);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating amenity");
            throw;
        }
    }

    public async Task<int> UpdateAsync(StadiumAmenity amenity)
    {
        try
        {
            context.StadiumAmenities.Update(amenity);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating amenity with id: {Id}", amenity.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(StadiumAmenity amenity)
    {
        try
        {
            context.StadiumAmenities.Remove(amenity);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting amenity with id: {Id}", amenity.Id);
            throw;
        }
    }
}
