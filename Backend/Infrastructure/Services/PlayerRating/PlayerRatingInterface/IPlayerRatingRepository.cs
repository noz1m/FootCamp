using Domain.Entities;

namespace Infrastructure.PlayerRatings.Interfaces;

public interface IPlayerRatingRepository
{
    // Отслеживаемая запись рейтинга; если её нет — создаётся со стартовым рейтингом (сохраняется в SaveChangesAsync)
    Task<PlayerRating> GetOrCreateAsync(string userId, string gameName);
    Task<List<PlayerRating>> GetByUserAsync(string userId);
    Task<List<PlayerRating>> GetTopAsync(string gameName, int top);
    Task<int> SaveChangesAsync();
}
