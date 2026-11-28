namespace Domain.DTOs.PlayerDTOs;

public class PlayerMatchHistoryDTOs
{
    public Guid TournamentMatchId { get; set; }
    public Guid TournamentId { get; set; }
    public string TournamentName { get; set; } = null!;
    public string? GameName { get; set; }
    public int Round { get; set; }
    public string? OpponentId { get; set; }
    public string? OpponentFullName { get; set; }
    public int? PlayerScore { get; set; }
    public int? OpponentScore { get; set; }
    public string Result { get; set; } = null!; // win, loss
    public DateTime? PlayedAt { get; set; }
}
