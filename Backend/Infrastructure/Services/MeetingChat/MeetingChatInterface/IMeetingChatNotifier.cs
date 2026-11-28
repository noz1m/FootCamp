using Domain.DTOs.MeetingChatDTOs;

namespace Infrastructure.MeetingChats.Interfaces;

// Рассылка событий чата в реальном времени (реализация на SignalR — в Webapi).
// Сервис чата не зависит от транспорта: без SignalR используется NullMeetingChatNotifier.
public interface IMeetingChatNotifier
{
    Task MessageSentAsync(GetMeetingMessageDTOs message);
    Task MessageDeletedAsync(Guid matchId, Guid messageId);
}

public class NullMeetingChatNotifier : IMeetingChatNotifier
{
    public Task MessageSentAsync(GetMeetingMessageDTOs message) => Task.CompletedTask;
    public Task MessageDeletedAsync(Guid matchId, Guid messageId) => Task.CompletedTask;
}
