namespace Domain.Entities;

public class MatchRequest
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; }
    public Match Match { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public string Type { get; set; } = "request"; // ADD: request (запрос на участие), invitation (приглашение)
    public string Status { get; set; } = null!; // request: pending, approved, rejected, cancelled | invitation: invited, accepted, declined
    public string? InvitedById { get; set; } // ADD: Кто пригласил
    public int? Team { get; set; } // ADD: Номер команды (1/2) для командных форматов
    public string? Role { get; set; } // ADD: Captain, Support и т.д.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // ADD
    public DateTime? ResponsedAt { get; set; } // ADD: Когда был ответ на запрос
}