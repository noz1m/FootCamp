using System.Security.Claims;
using Domain.DTOs.MeetingChatDTOs;
using Infrastructure.MeetingChats.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace WebApi.Hubs;

// Чат встречи в реальном времени: /hubs/meeting-chat?access_token=<JWT>
// Клиент вызывает JoinMeeting(matchId) — true, если доступ есть, — и получает события:
//   "MessageSent"    — GetMeetingMessageDTOs
//   "MessageDeleted" — { matchId, messageId }
// Отправка и удаление сообщений — через REST (/api/meetings/{id}/messages), хаб только доставляет события.
[Authorize]
public class MeetingChatHub(IMeetingChatService chatService, ILogger<MeetingChatHub> logger) : Hub
{
    public static string GroupName(Guid matchId) => $"meeting:{matchId}";

    // Отказ — обычная ситуация (не участник), а не ошибка сервера, поэтому возвращаем false, а не исключение
    public async Task<bool> JoinMeeting(Guid matchId)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = Context.User?.IsInRole("Admin") ?? false;

        if (userId == null || !await chatService.CanAccessAsync(matchId, userId, isAdmin))
        {
            logger.LogInformation("User {UserId} was denied access to chat of meeting {MatchId}", userId, matchId);
            return false;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(matchId));
        logger.LogInformation("User {UserId} joined chat of meeting {MatchId}", userId, matchId);
        return true;
    }

    public Task LeaveMeeting(Guid matchId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(matchId));
}

public class SignalRMeetingChatNotifier(IHubContext<MeetingChatHub> hub) : IMeetingChatNotifier
{
    public Task MessageSentAsync(GetMeetingMessageDTOs message) =>
        hub.Clients.Group(MeetingChatHub.GroupName(message.MatchId)).SendAsync("MessageSent", message);

    public Task MessageDeletedAsync(Guid matchId, Guid messageId) =>
        hub.Clients.Group(MeetingChatHub.GroupName(matchId)).SendAsync("MessageDeleted", new { matchId, messageId });
}
