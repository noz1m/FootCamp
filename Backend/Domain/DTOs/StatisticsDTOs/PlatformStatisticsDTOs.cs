namespace Domain.DTOs.StatisticsDTOs;

public class PlatformStatisticsDTOs
{
    public int TotalUsers { get; set; }
    public int NewUsersLast30Days { get; set; }
    public int ActiveUsersLast7Days { get; set; }
    public int BlockedUsers { get; set; }
    public int TotalStadiums { get; set; }
    public int TotalComputerClubs { get; set; }
    public int PendingStadiums { get; set; }
    public int TotalBookings { get; set; }
    public int BookingsLast30Days { get; set; }
    public Dictionary<string, int> BookingsByStatus { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    public decimal RevenueLast30Days { get; set; }
    public int TotalReviews { get; set; }
    public int PendingReports { get; set; }
    public int TotalMatches { get; set; }
}
