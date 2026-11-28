namespace Domain.Entities;

public class Tournament
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; } // встреча на основе которой создан турнир
    public Match Match { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Format { get; set; } = null!; // single_elimination, round_robin
    public string Status { get; set; } = null!; // in_progress, completed
    public string? WinnerId { get; set; }
    public ApplicationUser? Winner { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    // navigation properties
    public List<TournamentMatch> Matches { get; set; } = [];
}
