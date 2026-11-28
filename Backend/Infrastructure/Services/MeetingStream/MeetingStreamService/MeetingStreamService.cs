using System.Net;
using System.Security.Claims;
using Domain.ApiResponse;
using Domain.DTOs.MeetingChatDTOs;
using Infrastructure.Helpers;
using Infrastructure.Matches.Interfaces;
using Infrastructure.MeetingStreams.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.MeetingStreams.Services;

public class MeetingStreamService(
    IMatchRepository matchRepository,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<MeetingStreamService> logger) : IMeetingStreamService
{
    private string? GetCurrentUserId() =>
        httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    private bool IsAdmin() =>
        httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;

    public async Task<Response<string?>> SetStreamAsync(Guid matchId, SetStreamDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<string?>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var match = await matchRepository.GetByIdAsync(matchId);
            if (match == null)
                return Response<string?>.Fail("Meeting not found.", HttpStatusCode.NotFound);

            if (match.CreatorId != userId && !IsAdmin())
                return Response<string?>.Fail("Only the organizer can set the stream.", HttpStatusCode.Forbidden);

            if (match.Status is "cancelled" or "completed")
                return Response<string?>.Fail($"Meeting is {match.Status}.", HttpStatusCode.BadRequest);

            var url = string.IsNullOrWhiteSpace(dto.StreamUrl) ? null : dto.StreamUrl.Trim();
            if (url != null && !StreamHelper.IsValidStreamUrl(url))
                return Response<string?>.Fail("Stream URL must be an https link to a Twitch channel or YouTube video.", HttpStatusCode.BadRequest);

            var isNewStream = url != null && url != match.StreamUrl;

            // Сохраняем без графа связанных сущностей
            var participants = match.Requests
                .Where(MatchHelper.IsActiveParticipant)
                .Select(r => r.UserId)
                .ToList();

            match.StreamUrl = url;
            match.Stadium = null!;
            match.Creator = null!;
            match.SportType = null;
            match.Game = null;
            match.Requests = [];
            await matchRepository.UpdateAsync(match);

            if (isNewStream)
            {
                var platform = StreamHelper.GetPlatform(url!);
                foreach (var participantId in participants.Where(p => p != userId))
                    await notificationService.NotifyAsync(participantId, "meeting_stream", "Meeting is streamed",
                        $"'{match.Title ?? "Meeting"}' will be streamed on {platform}: {url}");
            }

            return Response<string?>.Success(url, url == null ? "Stream removed." : "Stream link saved.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while setting stream for match {MatchId}", matchId);
            return Response<string?>.Fail("Failed to set stream.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<byte[]>> GetStreamQrAsync(Guid matchId)
    {
        try
        {
            var match = await matchRepository.GetByIdAsync(matchId);
            if (match == null)
                return Response<byte[]>.Fail("Meeting not found.", HttpStatusCode.NotFound);

            // QR приватной встречи видят только её участники
            if (!match.IsPublic)
            {
                var userId = GetCurrentUserId();
                var isMember = userId != null && (match.CreatorId == userId ||
                    match.Requests.Any(r => r.UserId == userId && MatchHelper.IsActiveParticipant(r)));
                if (!isMember && !IsAdmin())
                    return Response<byte[]>.Fail("Meeting not found.", HttpStatusCode.NotFound);
            }

            if (string.IsNullOrEmpty(match.StreamUrl))
                return Response<byte[]>.Fail("This meeting has no stream.", HttpStatusCode.NotFound);

            return Response<byte[]>.Success(StreamHelper.GenerateQrPng(match.StreamUrl), "QR code generated.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while generating stream QR for match {MatchId}", matchId);
            return Response<byte[]>.Fail("Failed to generate QR code.", HttpStatusCode.InternalServerError);
        }
    }
}
