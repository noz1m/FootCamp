using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Workstations.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Workstations.Repositories;

public class WorkstationRepository(
    DataContext context,
    ILogger<WorkstationRepository> logger) : IWorkstationRepository
{
    public async Task<List<PCWorkstation>> GetByClubIdAsync(Guid clubId, string? workstationType = null)
    {
        try
        {
            var query = context.PCWorkstations.Where(w => w.ClubId == clubId);

            if (!string.IsNullOrEmpty(workstationType))
                query = query.Where(w => w.WorkstationType == workstationType.ToLower());

            return await query
                .OrderBy(w => w.WorkstationNumber)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting workstations for clubId: {ClubId}", clubId);
            throw;
        }
    }

    public async Task<List<PCWorkstation>> GetByIdsAsync(Guid clubId, List<Guid> ids)
    {
        try
        {
            return await context.PCWorkstations
                .Where(w => w.ClubId == clubId && ids.Contains(w.Id))
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting workstations by ids for clubId: {ClubId}", clubId);
            throw;
        }
    }

    public async Task<PCWorkstation?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.PCWorkstations
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting workstation with id: {Id}", id);
            throw;
        }
    }

    public async Task<bool> NumberExistsAsync(Guid clubId, int workstationNumber, Guid? excludeId = null)
    {
        try
        {
            return await context.PCWorkstations.AnyAsync(w =>
                w.ClubId == clubId &&
                w.WorkstationNumber == workstationNumber &&
                (excludeId == null || w.Id != excludeId));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while checking workstation number for clubId: {ClubId}", clubId);
            throw;
        }
    }

    public async Task<bool> HasActiveBookingsAsync(Guid workstationId)
    {
        try
        {
            return await context.BookingPCs.AnyAsync(bp =>
                bp.WorkstationId == workstationId &&
                bp.Booking.Status != "cancelled" &&
                bp.Booking.Status != "completed");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while checking bookings for workstation: {Id}", workstationId);
            throw;
        }
    }

    public async Task<int> CreateAsync(PCWorkstation workstation)
    {
        try
        {
            await context.PCWorkstations.AddAsync(workstation);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating workstation");
            throw;
        }
    }

    public async Task<int> UpdateAsync(PCWorkstation workstation)
    {
        try
        {
            workstation.UpdatedAt = DateTime.UtcNow;
            context.PCWorkstations.Update(workstation);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating workstation with id: {Id}", workstation.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(PCWorkstation workstation)
    {
        try
        {
            context.PCWorkstations.Remove(workstation);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting workstation with id: {Id}", workstation.Id);
            throw;
        }
    }
}
