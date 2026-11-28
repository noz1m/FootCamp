namespace Domain.Entities;

public class ComputerClubSpec
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public Stadium Stadium { get; set; } = null!;
    public int TotalPCs { get; set; }
    public bool VIPZoneAvailable { get; set; }
    public bool ConsoleZoneAvailable { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
