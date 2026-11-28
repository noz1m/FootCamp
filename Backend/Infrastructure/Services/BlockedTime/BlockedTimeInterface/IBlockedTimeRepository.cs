using Domain.Entities;

namespace Infrastructure.BlockedTimes.Interfaces;

public interface IBlockedTimeRepository
{
    Task<List<BlockedTime>> GetByStadiumIdAsync(Guid stadiumId, DateTime? from, DateTime? to);
    Task<BlockedTime?> GetByIdAsync(Guid id);

    // workstationIds = null — только блокировки всего объекта; иначе — блокировки объекта + указанных ПК
    Task<List<BlockedTime>> GetOverlappingAsync(Guid stadiumId, DateTime startTime, DateTime endTime, List<Guid>? workstationIds);
    Task<int> CreateAsync(BlockedTime blockedTime);
    Task<int> DeleteAsync(BlockedTime blockedTime);
}
