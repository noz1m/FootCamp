namespace Domain.Entities;

public class SupportedGame
{
    public Guid Id { get; set; }
    public Guid ClubId { get; set; }
    public Stadium Club { get; set; } = null!;
    public string GameName { get; set; } = null!; // CS2, Dota 2, Valorant ...
    public string? GameIcon { get; set; }
    public bool IsInstalled { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
