namespace Domain.DTOs.StadiumScheduleDTOs;

public class AvailableSlotDTOs
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsAvailable { get; set; }
    public decimal Price { get; set; }
}
