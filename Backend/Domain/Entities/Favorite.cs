namespace Domain.Entities;

public class Favorite
{
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public Guid StadiumId { get; set; }
    public Stadium Stadium { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
