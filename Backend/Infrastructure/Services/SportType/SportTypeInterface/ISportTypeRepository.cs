using Domain.Entities;

namespace Infrastructure.SportTypes.Interfaces;

public interface ISportTypeRepository
{
    Task<List<SportType>> GetAllAsync();
    Task<SportType?> GetByIdAsync(Guid id);
    Task<SportType?> GetByNameAsync(string name);
    Task<int> CreateAsync(SportType sportType);
    Task<int> UpdateAsync(SportType sportType);
    Task<int> DeleteAsync(SportType sportType);
}
