namespace Domain.Entities;

public class TournamentMatch
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public string Bracket { get; set; } = "winners"; // winners, losers, grand_final (losers/grand_final — только для double elimination)
    public int Round { get; set; } // 1, 2, 3 ...
    public int Position { get; set; } // позиция в раунде (для сетки)
    public string? Player1Id { get; set; }
    public ApplicationUser? Player1 { get; set; }
    public string? Player2Id { get; set; }
    public ApplicationUser? Player2 { get; set; }
    public int? Score1 { get; set; }
    public int? Score2 { get; set; }

    // Статистика для шутеров (CS2, Valorant и т.д.) — необязательна, используется для среднего KDA
    public int? Player1Kills { get; set; }
    public int? Player1Deaths { get; set; }
    public int? Player1Assists { get; set; }
    public int? Player2Kills { get; set; }
    public int? Player2Deaths { get; set; }
    public int? Player2Assists { get; set; }
    public string? WinnerId { get; set; }
    public string Status { get; set; } = null!; // pending, scheduled, completed
    public DateTime? PlayedAt { get; set; }
}
