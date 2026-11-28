using Domain.ApiResponse;
using Domain.DTOs.NotificationDTOs;
using Domain.Filter;

namespace Infrastructure.Notifications.Interfaces;

public interface INotificationService
{
    Task<PagedResponse<GetNotificationDTOs>> GetMyNotificationsAsync(NotificationFilter filter);
    Task<Response<int>> GetUnreadCountAsync();
    Task<Response<bool>> MarkAsReadAsync(Guid id);
    Task<Response<bool>> MarkAllAsReadAsync();
    Task<Response<bool>> DeleteNotificationAsync(Guid id);
    Task<Response<List<NotificationSettingDTOs>>> GetMySettingsAsync();
    Task<Response<NotificationSettingDTOs>> UpdateMySettingAsync(NotificationSettingDTOs dto);

    // Внутренний метод для других сервисов: in-app уведомление + email (с учётом настроек пользователя)
    Task NotifyAsync(string userId, string type, string title, string message);
}
