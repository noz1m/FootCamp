using Domain.Entities;

namespace Infrastructure.Workstations.Interfaces;

public interface IWorkstationRepository
{
    Task<List<PCWorkstation>> GetByClubIdAsync(Guid clubId, string? workstationType = null);
    Task<List<PCWorkstation>> GetByIdsAsync(Guid clubId, List<Guid> ids);
    Task<PCWorkstation?> GetByIdAsync(Guid id);
    Task<bool> NumberExistsAsync(Guid clubId, int workstationNumber, Guid? excludeId = null);
    Task<bool> HasActiveBookingsAsync(Guid workstationId);
    Task<int> CreateAsync(PCWorkstation workstation);
    Task<int> UpdateAsync(PCWorkstation workstation);
    Task<int> DeleteAsync(PCWorkstation workstation);
}
