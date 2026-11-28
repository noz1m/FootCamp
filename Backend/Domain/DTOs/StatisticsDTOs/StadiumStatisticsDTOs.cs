namespace Domain.DTOs.StatisticsDTOs;

public class StadiumStatisticsDTOs
{
    public Guid StadiumId { get; set; }
    public string StadiumName { get; set; } = null!;
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int TotalBookings { get; set; }
    public int CompletedBookings { get; set; }
    public int CancelledBookings { get; set; }
    public decimal TotalRevenue { get; set; }
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public double BookedHours { get; set; }
    public double OccupancyRate { get; set; } // % загруженности относительно часов работы
    public List<RevenuePointDTOs> RevenueByDay { get; set; } = [];
    public List<RevenuePointDTOs> RevenueByMonth { get; set; } = [];
    public List<HourlyLoadDTOs> LoadByHour { get; set; } = []; // график загруженности
    public List<WorkstationStatisticsDTOs> Workstations { get; set; } = []; // только для компьютерных клубов
    public List<RevenueByTypeDTOs> RevenueByWorkstationType { get; set; } = [];
}

public class RevenuePointDTOs
{
    public string Period { get; set; } = null!; // yyyy-MM-dd или yyyy-MM
    public int Bookings { get; set; }
    public decimal Revenue { get; set; }
}

public class HourlyLoadDTOs
{
    public int Hour { get; set; } // 0-23
    public int Bookings { get; set; }
}

public class WorkstationStatisticsDTOs
{
    public Guid WorkstationId { get; set; }
    public int WorkstationNumber { get; set; }
    public string WorkstationType { get; set; } = null!;
    public int Bookings { get; set; }
    public double BookedHours { get; set; }
    public decimal Revenue { get; set; }
}

public class RevenueByTypeDTOs
{
    public string WorkstationType { get; set; } = null!;
    public decimal Revenue { get; set; }
}
