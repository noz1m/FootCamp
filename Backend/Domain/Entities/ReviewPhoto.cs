namespace Domain.Entities;

public class ReviewPhoto
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public string PhotoUrl { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
