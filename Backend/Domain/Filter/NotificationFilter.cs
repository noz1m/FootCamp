using Domain.Pagination;

namespace Domain.Filter;

public class NotificationFilter : ValidFilter
{
    public string? UserId { get; set; }
    public bool? IsRead { get; set; }
    public string? Type { get; set; }
}
