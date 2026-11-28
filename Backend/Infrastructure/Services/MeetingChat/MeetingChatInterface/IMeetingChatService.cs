using Domain.ApiResponse;
using Domain.DTOs.MeetingChatDTOs;

namespace Infrastructure.MeetingChats.Interfaces;

// Чат участников встречи (до и во время игры). Доступ — организатор, участники и админ.
public interface IMeetingChatService
{
    Task<Response<List<GetMeetingMessageDTOs>>> GetMessagesAsync(Guid matchId, DateTime? before, int take);
    Task<Response<GetMeetingMessageDTOs>> SendMessageAsync(Guid matchId, CreateMeetingMessageDTOs dto);
    Task<Response<bool>> DeleteMessageAsync(Guid matchId, Guid messageId);

    // Может ли пользователь читать чат встречи (для подключения к комнате SignalR)
    Task<bool> CanAccessAsync(Guid matchId, string userId, bool isAdmin);
}
