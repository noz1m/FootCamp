using Domain.DTOs.StatisticsDTOs;
using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.Statistics.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Statistics.Repositories;

public class StatisticsRepository(
    DataContext context,
    ILogger<StatisticsRepository> logger) : IStatisticsRepository
{
    public async Task<List<Booking>> GetStadiumBookingsAsync(Guid stadiumId, DateTime from, DateTime to)
    {
        try
        {
            return await context.Bookings
                .Include(b => b.Payment)
                .Include(b => b.BookingPCs)
                    .ThenInclude(bp => bp.Workstation)
                .AsSplitQuery()
                .Where(b => b.StadiumId == stadiumId && b.StartTime < to && b.EndTime > from)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting bookings for statistics, stadiumId: {StadiumId}", stadiumId);
            throw;
        }
    }

    public async Task<PlatformStatisticsDTOs> GetPlatformStatisticsAsync()
    {
        try
        {
            var now = DateTime.UtcNow;
            var monthAgo = now.AddDays(-30);
            var weekAgo = now.AddDays(-7);

            var bookingsByStatus = await context.Bookings
                .GroupBy(b => b.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            return new PlatformStatisticsDTOs
            {
                TotalUsers = await context.Users.CountAsync(),
                NewUsersLast30Days = await context.Users.CountAsync(u => u.CreatedAt >= monthAgo),
                ActiveUsersLast7Days = await context.Users.CountAsync(u => u.LastLoginAt >= weekAgo),
                BlockedUsers = await context.Users.CountAsync(u => !u.IsActive),
                TotalStadiums = await context.Stadiums.CountAsync(s => s.VenueType == "stadium"),
                TotalComputerClubs = await context.Stadiums.CountAsync(s => s.VenueType == "computer_club"),
                PendingStadiums = await context.Stadiums.CountAsync(s => !s.IsApproved && s.IsActive),
                TotalBookings = await context.Bookings.CountAsync(),
                BookingsLast30Days = await context.Bookings.CountAsync(b => b.CreatedAt >= monthAgo),
                BookingsByStatus = bookingsByStatus.ToDictionary(x => x.Status, x => x.Count),
                TotalRevenue = await context.Payments
                    .Where(p => p.Status == "completed")
                    .SumAsync(p => p.Amount),
                RevenueLast30Days = await context.Payments
                    .Where(p => p.Status == "completed" && p.CompletedAt >= monthAgo)
                    .SumAsync(p => p.Amount),
                TotalReviews = await context.Reviews.CountAsync(),
                PendingReports = await context.Reports.CountAsync(r => r.Status == "pending"),
                TotalMatches = await context.Matches.CountAsync()
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting platform statistics");
            throw;
        }
    }
}
