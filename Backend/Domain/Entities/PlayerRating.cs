namespace Domain.Entities;

// ELO-рейтинг игрока: общий (GameName = "overall") и отдельно по каждой игре
public class PlayerRating
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public string GameName { get; set; } = null!;
    public int Rating { get; set; } = 1000;
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
