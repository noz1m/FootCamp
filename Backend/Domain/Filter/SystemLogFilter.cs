using Domain.Pagination;

namespace Domain.Filter;

public class SystemLogFilter : ValidFilter
{
    public string? UserId { get; set; }
    public string? Method { get; set; }
    public string? Path { get; set; }
    public int? StatusCode { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
