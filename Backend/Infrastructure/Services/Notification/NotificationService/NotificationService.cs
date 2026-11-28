using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.NotificationDTOs;
using Domain.Entities;
using Domain.Filter;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.Services.Email.EmailInterface;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications.Services;

public class NotificationService(
    INotificationRepository notificationRepository,
    UserManager<ApplicationUser> userManager,
    IEmailService emailService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<NotificationService> logger,
    IMapper mapper) : INotificationService
{
    private static readonly string[] NotificationTypes =
    [
        "booking_confirmed", "booking_cancelled", "booking_reminder", "payment_completed",
        "meeting_invite", "invitation_response", "meeting_cancelled", "review_received", "report_status", "stadium_moderation", "meeting_stream"
    ];

    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<PagedResponse<GetNotificationDTOs>> GetMyNotificationsAsync(NotificationFilter filter)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetNotificationDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            filter.UserId = userId;
            var result = await notificationRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetNotificationDTOs>>(result.Data ?? []);

            return PagedResponse<GetNotificationDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Notifications retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting notifications");
            return PagedResponse<GetNotificationDTOs>.Fail("Failed to retrieve notifications.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<int>> GetUnreadCountAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<int>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var count = await notificationRepository.GetUnreadCountAsync(userId);
            return Response<int>.Success(count, "Unread notifications count retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while counting unread notifications");
            return Response<int>.Fail("Failed to retrieve unread count.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> MarkAsReadAsync(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var notification = await notificationRepository.GetByIdAsync(id);
            if (notification == null)
                return Response<bool>.Fail("Notification not found.", HttpStatusCode.NotFound);

            if (notification.UserId != userId)
                return Response<bool>.Fail("You are not authorized to update this notification.", HttpStatusCode.Forbidden);

            notification.IsRead = true;
            await notificationRepository.UpdateAsync(notification);

            return Response<bool>.Success(true, "Notification marked as read.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while marking notification {Id} as read", id);
            return Response<bool>.Fail("Failed to update notification.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> MarkAllAsReadAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var count = await notificationRepository.MarkAllAsReadAsync(userId);
            return Response<bool>.Success(true, $"{count} notifications marked as read.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while marking all notifications as read");
            return Response<bool>.Fail("Failed to update notifications.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteNotificationAsync(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var notification = await notificationRepository.GetByIdAsync(id);
            if (notification == null)
                return Response<bool>.Fail("Notification not found.", HttpStatusCode.NotFound);

            if (notification.UserId != userId)
                return Response<bool>.Fail("You are not authorized to delete this notification.", HttpStatusCode.Forbidden);

            await notificationRepository.DeleteAsync(notification);
            return Response<bool>.Success(true, "Notification deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting notification {Id}", id);
            return Response<bool>.Fail("Failed to delete notification.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<NotificationSettingDTOs>>> GetMySettingsAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<List<NotificationSettingDTOs>>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var saved = await notificationRepository.GetSettingsByUserIdAsync(userId);

            // По умолчанию все типы включены — возвращаем полный список
            var dto = NotificationTypes.Select(type =>
            {
                var setting = saved.FirstOrDefault(s => s.Type == type);
                return new NotificationSettingDTOs
                {
                    Type = type,
                    IsEmailEnabled = setting?.IsEmailEnabled ?? true,
                    IsInAppEnabled = setting?.IsInAppEnabled ?? true
                };
            }).ToList();

            return Response<List<NotificationSettingDTOs>>.Success(dto, "Notification settings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting notification settings");
            return Response<List<NotificationSettingDTOs>>.Fail("Failed to retrieve notification settings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<NotificationSettingDTOs>> UpdateMySettingAsync(NotificationSettingDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<NotificationSettingDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var setting = await notificationRepository.GetSettingAsync(userId, dto.Type)
                          ?? new NotificationSetting { UserId = userId, Type = dto.Type }; // Id сгенерирует EF (Added)

            setting.IsEmailEnabled = dto.IsEmailEnabled;
            setting.IsInAppEnabled = dto.IsInAppEnabled;
            await notificationRepository.SaveSettingAsync(setting);

            return Response<NotificationSettingDTOs>.Success(dto, "Notification setting updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating notification setting");
            return Response<NotificationSettingDTOs>.Fail("Failed to update notification setting.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task NotifyAsync(string userId, string type, string title, string message)
    {
        // Уведомления не должны ломать основной сценарий — все ошибки только логируем
        try
        {
            var setting = await notificationRepository.GetSettingAsync(userId, type);
            var inAppEnabled = setting?.IsInAppEnabled ?? true;
            var emailEnabled = setting?.IsEmailEnabled ?? true;

            if (inAppEnabled)
            {
                await notificationRepository.CreateAsync(new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Type = type,
                    Title = title,
                    Message = message,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (emailEnabled)
            {
                var user = await userManager.FindByIdAsync(userId);
                if (user?.Email != null)
                    await emailService.SendNotificationEmailAsync(user.Email, user.FullName, title, message);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send notification {Type} to user {UserId}", type, userId);
        }
    }
}
