namespace Domain.Entities;

public class NotificationSetting
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public string Type { get; set; } = null!; // тот же набор что и Notification.Type
    public bool IsEmailEnabled { get; set; } = true;
    public bool IsInAppEnabled { get; set; } = true;
}
