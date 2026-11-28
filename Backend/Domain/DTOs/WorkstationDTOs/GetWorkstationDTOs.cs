namespace Domain.DTOs.WorkstationDTOs;

public class GetWorkstationDTOs
{
    public Guid Id { get; set; }
    public Guid ClubId { get; set; }
    public int WorkstationNumber { get; set; }
    public string WorkstationType { get; set; } = null!;
    public string? Cpu { get; set; }
    public string? Gpu { get; set; }
    public int? RamGb { get; set; }
    public double? MonitorSize { get; set; }
    public int? MonitorHz { get; set; }
    public string? Peripherals { get; set; }
    public decimal PricePerHour { get; set; }
    public bool IsAvailable { get; set; }
    public int PositionX { get; set; }
    public int PositionY { get; set; }
}
