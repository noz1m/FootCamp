namespace Domain.DTOs.TournamentDTOs;

public class LeaderboardEntryDTOs
{
    public int Rank { get; set; }
    public string UserId { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public double WinRate { get; set; }
}
