using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;

namespace Infrastructure.Notifications.Interfaces;

public interface INotificationRepository
{
    Task<PagedResponse<Notification>> GetAllAsync(NotificationFilter filter);
    Task<Notification?> GetByIdAsync(Guid id);
    Task<int> GetUnreadCountAsync(string userId);
    Task<int> MarkAllAsReadAsync(string userId);
    Task<List<NotificationSetting>> GetSettingsByUserIdAsync(string userId);
    Task<NotificationSetting?> GetSettingAsync(string userId, string type);
    Task<int> CreateAsync(Notification notification);
    Task<int> UpdateAsync(Notification notification);
    Task<int> DeleteAsync(Notification notification);
    Task<int> SaveSettingAsync(NotificationSetting setting);
}
