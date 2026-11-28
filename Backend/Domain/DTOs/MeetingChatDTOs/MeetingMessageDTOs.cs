using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.MeetingChatDTOs;

public class CreateMeetingMessageDTOs
{
    [Required(ErrorMessage = "Message text is required.")]
    [StringLength(1000, MinimumLength = 1, ErrorMessage = "Message must be between 1 and 1000 characters.")]
    public string Text { get; set; } = null!;
}

public class GetMeetingMessageDTOs
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; }
    public string UserId { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public string Text { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class SetStreamDTOs
{
    // Ссылка на Twitch или YouTube; null или пустая строка — убрать трансляцию
    [StringLength(500, ErrorMessage = "Stream URL cannot exceed 500 characters.")]
    public string? StreamUrl { get; set; }
}
