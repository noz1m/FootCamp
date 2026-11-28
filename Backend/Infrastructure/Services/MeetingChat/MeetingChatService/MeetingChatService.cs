using System.Net;
using System.Security.Claims;
using Domain.ApiResponse;
using Domain.DTOs.MeetingChatDTOs;
using Domain.Entities;
using Infrastructure.Helpers;
using Infrastructure.Matches.Interfaces;
using Infrastructure.MeetingChats.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.MeetingChats.Services;

public class MeetingChatService(
    IMeetingChatRepository chatRepository,
    IMatchRepository matchRepository,
    IMeetingChatNotifier notifier,
    IHttpContextAccessor httpContextAccessor,
    ILogger<MeetingChatService> logger) : IMeetingChatService
{
    private const int MaxPageSize = 100;

    private string? GetCurrentUserId() =>
        httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    private bool IsAdmin() =>
        httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;

    // Писать и читать чат могут организатор и подтверждённые участники встречи
    private static bool IsMember(Match match, string userId) =>
        match.CreatorId == userId ||
        match.Requests.Any(r => r.UserId == userId && MatchHelper.IsActiveParticipant(r));

    private static GetMeetingMessageDTOs ToDto(MeetingMessage m, ApplicationUser? user) => new()
    {
        Id = m.Id,
        MatchId = m.MatchId,
        UserId = m.UserId,
        UserFullName = user?.FullName ?? string.Empty,
        AvatarUrl = user?.AvatarUrl,
        Text = m.Text,
        CreatedAt = m.CreatedAt
    };

    // Общие проверки: авторизован, встреча существует, пользователь — участник
    private async Task<(Match? Match, string? UserId, string? Error, HttpStatusCode Status)> AuthorizeAsync(Guid matchId)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return (null, null, "User not found in claims.", HttpStatusCode.Unauthorized);

        var match = await matchRepository.GetByIdAsync(matchId);
        if (match == null)
            return (null, userId, "Meeting not found.", HttpStatusCode.NotFound);

        if (!IsMember(match, userId) && !IsAdmin())
            return (match, userId, "Only meeting participants can access the chat.", HttpStatusCode.Forbidden);

        return (match, userId, null, HttpStatusCode.OK);
    }

    public async Task<bool> CanAccessAsync(Guid matchId, string userId, bool isAdmin)
    {
        var match = await matchRepository.GetByIdAsync(matchId);
        return match != null && (isAdmin || IsMember(match, userId));
    }

    // Сообщение уже сохранено — сбой рассылки в реальном времени не должен превращать отправку в ошибку
    private async Task BroadcastAsync(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to broadcast chat event");
        }
    }

    public async Task<Response<List<GetMeetingMessageDTOs>>> GetMessagesAsync(Guid matchId, DateTime? before, int take)
    {
        try
        {
            var (_, _, error, status) = await AuthorizeAsync(matchId);
            if (error != null)
                return Response<List<GetMeetingMessageDTOs>>.Fail(error, status);

            take = Math.Clamp(take, 1, MaxPageSize);
            var messages = await chatRepository.GetByMatchIdAsync(
                matchId, before == null ? null : ScheduleHelper.ToUtc(before.Value), take);

            // отдаём в хронологическом порядке — удобно для отображения чата
            var dto = messages.OrderBy(m => m.CreatedAt).Select(m => ToDto(m, m.User)).ToList();
            return Response<List<GetMeetingMessageDTOs>>.Success(dto, "Messages retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting chat for match {MatchId}", matchId);
            return Response<List<GetMeetingMessageDTOs>>.Fail("Failed to retrieve messages.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMeetingMessageDTOs>> SendMessageAsync(Guid matchId, CreateMeetingMessageDTOs dto)
    {
        try
        {
            var (match, userId, error, status) = await AuthorizeAsync(matchId);
            if (error != null)
                return Response<GetMeetingMessageDTOs>.Fail(error, status);

            if (match!.Status == "cancelled")
                return Response<GetMeetingMessageDTOs>.Fail("Meeting is cancelled.", HttpStatusCode.BadRequest);

            var text = dto.Text?.Trim();
            if (string.IsNullOrEmpty(text))
                return Response<GetMeetingMessageDTOs>.Fail("Message text is required.", HttpStatusCode.BadRequest);

            var message = new MeetingMessage
            {
                Id = Guid.NewGuid(),
                MatchId = matchId,
                UserId = userId!,
                Text = text,
                CreatedAt = DateTime.UtcNow
            };
            await chatRepository.CreateAsync(message);

            var saved = await chatRepository.GetByIdAsync(message.Id);
            var messageDto = ToDto(saved ?? message, saved?.User);
            await BroadcastAsync(() => notifier.MessageSentAsync(messageDto));
            return Response<GetMeetingMessageDTOs>.Created(messageDto, "Message sent successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while sending message to match {MatchId}", matchId);
            return Response<GetMeetingMessageDTOs>.Fail("Failed to send message.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteMessageAsync(Guid matchId, Guid messageId)
    {
        try
        {
            var (match, userId, error, status) = await AuthorizeAsync(matchId);
            if (error != null)
                return Response<bool>.Fail(error, status);

            var message = await chatRepository.GetByIdAsync(messageId);
            if (message == null || message.MatchId != matchId)
                return Response<bool>.Fail("Message not found.", HttpStatusCode.NotFound);

            // Удалить может автор, организатор встречи (модерация чата) или админ
            if (message.UserId != userId && match!.CreatorId != userId && !IsAdmin())
                return Response<bool>.Fail("You can delete only your own messages.", HttpStatusCode.Forbidden);

            message.User = null!;
            await chatRepository.DeleteAsync(message);
            await BroadcastAsync(() => notifier.MessageDeletedAsync(matchId, messageId));
            return Response<bool>.Success(true, "Message deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting message {MessageId}", messageId);
            return Response<bool>.Fail("Failed to delete message.", HttpStatusCode.InternalServerError);
        }
    }
}
