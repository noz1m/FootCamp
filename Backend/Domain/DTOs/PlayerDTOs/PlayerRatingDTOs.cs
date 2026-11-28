namespace Domain.DTOs.PlayerDTOs;

public class PlayerRatingDTOs
{
    public int Position { get; set; } // место в рейтинге (для топа игроков)
    public string UserId { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public string GameName { get; set; } = null!; // "overall" — общий рейтинг
    public int Rating { get; set; }
    public string Rank { get; set; } = null!; // Bronze, Silver, Gold, Platinum, Diamond
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
}
