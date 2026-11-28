using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.Data;
using Infrastructure.Notifications.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications.Repositories;

public class NotificationRepository(
    DataContext context,
    ILogger<NotificationRepository> logger,
    Pagination<Notification> pagination) : INotificationRepository
{
    public async Task<PagedResponse<Notification>> GetAllAsync(NotificationFilter filter)
    {
        try
        {
            var query = context.Notifications.AsQueryable();

            if (!string.IsNullOrEmpty(filter.UserId))
                query = query.Where(n => n.UserId == filter.UserId);

            if (filter.IsRead != null)
                query = query.Where(n => n.IsRead == filter.IsRead);

            if (!string.IsNullOrEmpty(filter.Type))
                query = query.Where(n => n.Type == filter.Type);

            query = query.OrderByDescending(n => n.CreatedAt);

            return await pagination.GetPagedAsync(query, filter.PageNumber, filter.PageSize);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting notifications");
            throw;
        }
    }

    public async Task<Notification?> GetByIdAsync(Guid id)
    {
        try
        {
            return await context.Notifications
                .AsNoTracking()
                .FirstOrDefaultAsync(n => n.Id == id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting notification with id: {Id}", id);
            throw;
        }
    }

    public async Task<int> GetUnreadCountAsync(string userId)
    {
        try
        {
            return await context.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while counting unread notifications for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<int> MarkAllAsReadAsync(string userId)
    {
        try
        {
            return await context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while marking all notifications as read for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<List<NotificationSetting>> GetSettingsByUserIdAsync(string userId)
    {
        try
        {
            return await context.NotificationSettings
                .Where(ns => ns.UserId == userId)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting notification settings for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<NotificationSetting?> GetSettingAsync(string userId, string type)
    {
        try
        {
            return await context.NotificationSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(ns => ns.UserId == userId && ns.Type == type);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting notification setting {Type} for user: {UserId}", type, userId);
            throw;
        }
    }

    public async Task<int> CreateAsync(Notification notification)
    {
        try
        {
            await context.Notifications.AddAsync(notification);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating notification");
            throw;
        }
    }

    public async Task<int> UpdateAsync(Notification notification)
    {
        try
        {
            context.Notifications.Update(notification);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating notification with id: {Id}", notification.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(Notification notification)
    {
        try
        {
            context.Notifications.Remove(notification);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting notification with id: {Id}", notification.Id);
            throw;
        }
    }

    public async Task<int> SaveSettingAsync(NotificationSetting setting)
    {
        try
        {
            context.NotificationSettings.Update(setting);
            return await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while saving notification setting for user: {UserId}", setting.UserId);
            throw;
        }
    }
}
