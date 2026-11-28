using Domain.Entities;

namespace Infrastructure.SupportedGames.Interfaces;

public interface ISupportedGameRepository
{
    Task<List<SupportedGame>> GetByClubIdAsync(Guid clubId);
    Task<SupportedGame?> GetByIdAsync(Guid id);
    Task<SupportedGame?> GetByNameAsync(Guid clubId, string gameName);
    Task<int> CreateAsync(SupportedGame game);
    Task<int> UpdateAsync(SupportedGame game);
    Task<int> DeleteAsync(SupportedGame game);
}
