namespace Domain.Entities;

public class PCWorkstation
{
    public Guid Id { get; set; }
    public Guid ClubId { get; set; }
    public Stadium Club { get; set; } = null!;
    public int WorkstationNumber { get; set; } // 1, 2, 3...
    public string WorkstationType { get; set; } = null!; // standard, vip, console
    public string? Cpu { get; set; }
    public string? Gpu { get; set; }
    public int? RamGb { get; set; }
    public double? MonitorSize { get; set; } // диагональ в дюймах
    public int? MonitorHz { get; set; }
    public string? Peripherals { get; set; } // мышь, клавиатура, наушники
    public decimal PricePerHour { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int PositionX { get; set; } // координаты на схеме зала
    public int PositionY { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // navigation properties
    public List<BookingPC> BookingPCs { get; set; } = [];
}
