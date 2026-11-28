namespace Domain.DTOs.MatchRequestDTOs;

public class GetMatchRequestDTOs
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; }
    public DateTime MatchTime { get; set; }
    public string UserId { get; set; } = null!;
    public string UserFullName { get; set; } = null!;
    public string? MatchTitle { get; set; }
    public string? UserAvatarUrl { get; set; }
    public string Type { get; set; } = null!; // request, invitation
    public string Status { get; set; } = null!;
    public int? Team { get; set; }
    public string? Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResponsedAt { get; set; }
}
