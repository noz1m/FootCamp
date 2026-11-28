using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.NotificationDTOs;

public class NotificationSettingDTOs
{
    [Required(ErrorMessage = "Type is required.")]
    [RegularExpression("^(booking_confirmed|booking_cancelled|booking_reminder|payment_completed|meeting_invite|invitation_response|meeting_cancelled|review_received|report_status|stadium_moderation|meeting_stream)$",
        ErrorMessage = "Invalid notification type.")]
    public string Type { get; set; } = null!;

    public bool IsEmailEnabled { get; set; } = true;
    public bool IsInAppEnabled { get; set; } = true;
}
