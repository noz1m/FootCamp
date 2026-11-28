using Domain.Pagination;

namespace Domain.Filter;

public class ReportFilter : ValidFilter
{
    public string? Status { get; set; }      // pending, resolved, rejected
    public string? EntityType { get; set; }  // review, stadium, user
    public string? ReporterId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
