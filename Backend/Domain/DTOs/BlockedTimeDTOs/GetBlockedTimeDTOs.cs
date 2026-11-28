namespace Domain.DTOs.BlockedTimeDTOs;

public class GetBlockedTimeDTOs
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public Guid? WorkstationId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
