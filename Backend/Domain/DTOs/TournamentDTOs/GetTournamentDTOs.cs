namespace Domain.DTOs.TournamentDTOs;

public class GetTournamentDTOs
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; }
    public string Name { get; set; } = null!;
    public string Format { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string? WinnerId { get; set; }
    public string? WinnerFullName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<GetTournamentMatchDTOs> Matches { get; set; } = [];
    public List<LeaderboardEntryDTOs> Standings { get; set; } = []; // таблица лидеров турнира
}

public class GetTournamentMatchDTOs
{
    public Guid Id { get; set; }
    public string Bracket { get; set; } = null!; // winners, losers, grand_final
    public int Round { get; set; }
    public int Position { get; set; }
    public string? Player1Id { get; set; }
    public string? Player1FullName { get; set; }
    public string? Player2Id { get; set; }
    public string? Player2FullName { get; set; }
    public int? Score1 { get; set; }
    public int? Score2 { get; set; }
    public int? Player1Kills { get; set; }
    public int? Player1Deaths { get; set; }
    public int? Player1Assists { get; set; }
    public int? Player2Kills { get; set; }
    public int? Player2Deaths { get; set; }
    public int? Player2Assists { get; set; }
    public string? WinnerId { get; set; }
    public string Status { get; set; } = null!;
    public DateTime? PlayedAt { get; set; }
}
