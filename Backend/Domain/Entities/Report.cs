namespace Domain.Entities;

public class Report
{
    public Guid Id { get; set; }
    public string ReporterId { get; set; } = null!;
    public ApplicationUser Reporter { get; set; } = null!;
    public string EntityType { get; set; } = null!; // review, stadium, user
    public string EntityId { get; set; } = null!; // ID объекта (Guid или string для пользователя)
    public string Reason { get; set; } = null!; // spam, fake, abuse, inappropriate, other
    public string? Description { get; set; }
    public string Status { get; set; } = null!; // pending, resolved, rejected
    public string? AdminResponse { get; set; }
    public string? ResolvedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
