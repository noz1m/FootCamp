using Domain.DTOs.MeetingChatDTOs;
using Infrastructure.MeetingChats.Interfaces;
using Infrastructure.MeetingStreams.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

// Чат участников встречи и трансляция (Twitch/YouTube + QR-код)
[ApiController]
[Route("api/meetings/{matchId:guid}")]
public class MeetingChatController(
    IMeetingChatService chatService,
    IMeetingStreamService streamService,
    ILogger<MeetingChatController> logger) : ControllerBase
{
    // ===== CHAT =====

    // Последние сообщения; для подгрузки истории передайте before = createdAt самого старого сообщения
    [Authorize]
    [HttpGet("messages")]
    public async Task<IActionResult> GetMessages(Guid matchId, [FromQuery] DateTime? before, [FromQuery] int take = 50)
    {
        logger.LogInformation("Getting chat messages for meeting: {MatchId}", matchId);
        var result = await chatService.GetMessagesAsync(matchId, before, take);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPost("messages")]
    public async Task<IActionResult> SendMessage(Guid matchId, [FromBody] CreateMeetingMessageDTOs dto)
    {
        logger.LogInformation("Sending chat message to meeting: {MatchId}", matchId);
        var result = await chatService.SendMessageAsync(matchId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpDelete("messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid matchId, Guid messageId)
    {
        logger.LogInformation("Deleting chat message {MessageId} in meeting: {MatchId}", messageId, matchId);
        var result = await chatService.DeleteMessageAsync(matchId, messageId);
        return StatusCode(result.StatusCode, result);
    }

    // ===== STREAM =====

    [Authorize]
    [HttpPut("stream")]
    public async Task<IActionResult> SetStream(Guid matchId, [FromBody] SetStreamDTOs dto)
    {
        logger.LogInformation("Setting stream for meeting: {MatchId}", matchId);
        var result = await streamService.SetStreamAsync(matchId, dto);
        return StatusCode(result.StatusCode, result);
    }

    // PNG с QR-кодом ссылки на трансляцию — для зрителей (публичные встречи доступны без авторизации)
    [HttpGet("stream/qr")]
    public async Task<IActionResult> GetStreamQr(Guid matchId)
    {
        logger.LogInformation("Generating stream QR for meeting: {MatchId}", matchId);
        var result = await streamService.GetStreamQrAsync(matchId);
        if (!result.IsSuccess)
            return StatusCode(result.StatusCode, result);

        return File(result.Data!, "image/png", $"meeting-{matchId}-stream.png");
    }
}
