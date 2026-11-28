namespace Domain.Entities;

public class Notification
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public string Type { get; set; } = null!; // booking_confirmed, booking_cancelled, payment_completed, meeting_invite, invitation_response, meeting_cancelled, review_received, report_status, stadium_moderation, meeting_stream
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
