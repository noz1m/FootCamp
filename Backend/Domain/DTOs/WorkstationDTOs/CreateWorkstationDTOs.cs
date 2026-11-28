using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.WorkstationDTOs;

public class CreateWorkstationDTOs
{
    [Range(1, 10000, ErrorMessage = "Workstation number must be 1 or greater.")]
    public int WorkstationNumber { get; set; }

    [Required(ErrorMessage = "Workstation type is required.")]
    [RegularExpression("^(standard|vip|console)$", ErrorMessage = "Workstation type must be: standard, vip or console.")]
    public string WorkstationType { get; set; } = null!;

    [StringLength(100)] public string? Cpu { get; set; }
    [StringLength(100)] public string? Gpu { get; set; }

    [Range(1, 1024, ErrorMessage = "RAM must be between 1 and 1024 GB.")]
    public int? RamGb { get; set; }

    [Range(10, 100, ErrorMessage = "Monitor size must be between 10 and 100 inches.")]
    public double? MonitorSize { get; set; }

    [Range(30, 1000, ErrorMessage = "Monitor refresh rate must be between 30 and 1000 Hz.")]
    public int? MonitorHz { get; set; }

    [StringLength(300)] public string? Peripherals { get; set; }

    [Required(ErrorMessage = "Price per hour is required.")]
    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0.")]
    public decimal PricePerHour { get; set; }

    public bool IsAvailable { get; set; } = true;

    [Range(0, 1000)] public int PositionX { get; set; }
    [Range(0, 1000)] public int PositionY { get; set; }
}
