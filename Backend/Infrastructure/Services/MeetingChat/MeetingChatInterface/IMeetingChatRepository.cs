using Domain.Entities;

namespace Infrastructure.MeetingChats.Interfaces;

public interface IMeetingChatRepository
{
    // Последние сообщения встречи (новые первыми); before — для подгрузки более старых
    Task<List<MeetingMessage>> GetByMatchIdAsync(Guid matchId, DateTime? before, int take);
    Task<MeetingMessage?> GetByIdAsync(Guid id);
    Task<int> CreateAsync(MeetingMessage message);
    Task<int> DeleteAsync(MeetingMessage message);
}
