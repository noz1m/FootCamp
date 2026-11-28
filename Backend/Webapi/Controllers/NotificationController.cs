using Domain.DTOs.NotificationDTOs;
using Domain.Filter;
using Infrastructure.Notifications.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationController(
    INotificationService notificationService,
    ILogger<NotificationController> logger) : ControllerBase
{
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] NotificationFilter filter)
    {
        logger.LogInformation("Getting notifications for current user");
        var result = await notificationService.GetMyNotificationsAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        logger.LogInformation("Getting unread notifications count");
        var result = await notificationService.GetUnreadCountAsync();
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        logger.LogInformation("Marking notification {Id} as read", id);
        var result = await notificationService.MarkAsReadAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        logger.LogInformation("Marking all notifications as read");
        var result = await notificationService.MarkAllAsReadAsync();
        return StatusCode(result.StatusCode, result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        logger.LogInformation("Deleting notification {Id}", id);
        var result = await notificationService.DeleteNotificationAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // Настройки уведомлений (включить/выключить типы)
    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
    {
        logger.LogInformation("Getting notification settings");
        var result = await notificationService.GetMySettingsAsync();
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSetting([FromBody] NotificationSettingDTOs dto)
    {
        logger.LogInformation("Updating notification setting {Type}", dto.Type);
        var result = await notificationService.UpdateMySettingAsync(dto);
        return StatusCode(result.StatusCode, result);
    }
}
