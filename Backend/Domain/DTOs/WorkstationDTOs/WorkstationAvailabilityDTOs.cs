namespace Domain.DTOs.WorkstationDTOs;

public class WorkstationAvailabilityDTOs
{
    public Guid WorkstationId { get; set; }
    public int WorkstationNumber { get; set; }
    public string WorkstationType { get; set; } = null!;
    public decimal PricePerHour { get; set; }
    public int PositionX { get; set; }
    public int PositionY { get; set; }
    public string Status { get; set; } = null!; // free, busy, blocked, unavailable
}
