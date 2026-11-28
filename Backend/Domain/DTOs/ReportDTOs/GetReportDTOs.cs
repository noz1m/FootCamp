namespace Domain.DTOs.ReportDTOs;

public class GetReportDTOs
{
    public Guid Id { get; set; }
    public string ReporterId { get; set; } = null!;
    public string ReporterFullName { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public string EntityId { get; set; } = null!;
    public string Reason { get; set; } = null!;
    public string? Description { get; set; }
    public string Status { get; set; } = null!;
    public string? AdminResponse { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
