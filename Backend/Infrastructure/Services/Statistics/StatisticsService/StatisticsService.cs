using System.Net;
using System.Security.Claims;
using Domain.ApiResponse;
using Domain.DTOs.StatisticsDTOs;
using Domain.Entities;
using Infrastructure.Helpers;
using Infrastructure.StadiumSchedules.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Statistics.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Statistics.Services;

public class StatisticsService(
    IStatisticsRepository statisticsRepository,
    IStadiumRepository stadiumRepository,
    IStadiumScheduleRepository scheduleRepository,
    IHttpContextAccessor httpContextAccessor,
    ILogger<StatisticsService> logger) : IStatisticsService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Фактически полученная сумма по брони: оплата минус возврат
    private static decimal GetRevenue(Booking booking)
    {
        if (booking.Payment == null)
            return 0;

        return booking.Payment.Status switch
        {
            "completed" => booking.Payment.Amount,
            "refunded" => booking.Payment.Amount - (booking.RefundAmount ?? booking.Payment.Amount),
            _ => 0
        };
    }

    public async Task<Response<StadiumStatisticsDTOs>> GetStadiumStatisticsAsync(Guid stadiumId, DateTime? from, DateTime? to)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<StadiumStatisticsDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (stadium.OwnerId != GetCurrentUserId() && !isAdmin)
                return Response<StadiumStatisticsDTOs>.Fail("You are not authorized to view statistics of this stadium.", HttpStatusCode.Forbidden);

            // По умолчанию — последние 30 дней
            var periodTo = to != null ? ScheduleHelper.ToUtc(to.Value) : DateTime.UtcNow;
            var periodFrom = from != null ? ScheduleHelper.ToUtc(from.Value) : periodTo.AddDays(-30);
            if (periodFrom >= periodTo)
                return Response<StadiumStatisticsDTOs>.Fail("'from' must be earlier than 'to'.", HttpStatusCode.BadRequest);

            var bookings = await statisticsRepository.GetStadiumBookingsAsync(stadiumId, periodFrom, periodTo);
            var active = bookings.Where(b => b.Status != "cancelled").ToList();
            var schedules = await scheduleRepository.GetByStadiumIdAsync(stadiumId);

            // Загруженность: для клуба считаем ПК-часы относительно всех мест
            var isClub = stadium.VenueType == "computer_club";
            var units = isClub ? Math.Max(stadium.Workstations.Count, 1) : 1;
            var bookedUnitHours = active.Sum(b =>
            {
                var hours = (b.EndTime - b.StartTime).TotalHours;
                return isClub && b.BookingType == "specific_pcs" ? hours * b.BookingPCs.Count : hours * units;
            });
            var openHours = ScheduleHelper.GetOpenHours(schedules, periodFrom, periodTo);

            var loadByHour = Enumerable.Range(0, 24).Select(hour => new HourlyLoadDTOs
            {
                Hour = hour,
                Bookings = active.Count(b =>
                {
                    // час — по местному времени платформы
                    for (var t = b.StartTime; t < b.EndTime; t = t.AddHours(1))
                        if (ScheduleHelper.UtcToLocal(t).Hour == hour) return true;
                    return false;
                })
            }).ToList();

            var stats = new StadiumStatisticsDTOs
            {
                StadiumId = stadium.Id,
                StadiumName = stadium.Name,
                From = periodFrom,
                To = periodTo,
                TotalBookings = bookings.Count,
                CompletedBookings = bookings.Count(b => b.Status == "completed"),
                CancelledBookings = bookings.Count(b => b.Status == "cancelled"),
                TotalRevenue = bookings.Sum(GetRevenue),
                AverageRating = stadium.Reviews.Count == 0 ? 0 : Math.Round(stadium.Reviews.Average(r => r.Rating), 2),
                TotalReviews = stadium.Reviews.Count,
                BookedHours = Math.Round(active.Sum(b => (b.EndTime - b.StartTime).TotalHours), 1),
                OccupancyRate = openHours <= 0 ? 0 : Math.Round(Math.Min(100, 100 * bookedUnitHours / (openHours * units)), 1),
                RevenueByDay = bookings
                    .GroupBy(b => b.StartTime.ToString("yyyy-MM-dd"))
                    .OrderBy(g => g.Key)
                    .Select(g => new RevenuePointDTOs { Period = g.Key, Bookings = g.Count(), Revenue = g.Sum(GetRevenue) })
                    .ToList(),
                RevenueByMonth = bookings
                    .GroupBy(b => b.StartTime.ToString("yyyy-MM"))
                    .OrderBy(g => g.Key)
                    .Select(g => new RevenuePointDTOs { Period = g.Key, Bookings = g.Count(), Revenue = g.Sum(GetRevenue) })
                    .ToList(),
                LoadByHour = loadByHour
            };

            if (isClub)
            {
                var pcBookings = active
                    .Where(b => b.BookingType == "specific_pcs")
                    .SelectMany(b => b.BookingPCs.Select(bp => new
                    {
                        bp.WorkstationId,
                        Hours = (b.EndTime - b.StartTime).TotalHours,
                        Revenue = Math.Round((decimal)(b.EndTime - b.StartTime).TotalHours * bp.PricePerHour, 2)
                    }))
                    .ToList();

                stats.Workstations = stadium.Workstations
                    .OrderBy(w => w.WorkstationNumber)
                    .Select(w =>
                    {
                        var items = pcBookings.Where(p => p.WorkstationId == w.Id).ToList();
                        return new WorkstationStatisticsDTOs
                        {
                            WorkstationId = w.Id,
                            WorkstationNumber = w.WorkstationNumber,
                            WorkstationType = w.WorkstationType,
                            Bookings = items.Count,
                            BookedHours = Math.Round(items.Sum(i => i.Hours), 1),
                            Revenue = items.Sum(i => i.Revenue)
                        };
                    })
                    .ToList();

                stats.RevenueByWorkstationType = stats.Workstations
                    .GroupBy(w => w.WorkstationType)
                    .Select(g => new RevenueByTypeDTOs { WorkstationType = g.Key, Revenue = g.Sum(w => w.Revenue) })
                    .ToList();
            }

            return Response<StadiumStatisticsDTOs>.Success(stats, "Stadium statistics retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting statistics for stadium {StadiumId}", stadiumId);
            return Response<StadiumStatisticsDTOs>.Fail("Failed to retrieve statistics.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<PlatformStatisticsDTOs>> GetPlatformStatisticsAsync()
    {
        try
        {
            var stats = await statisticsRepository.GetPlatformStatisticsAsync();
            return Response<PlatformStatisticsDTOs>.Success(stats, "Platform statistics retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting platform statistics");
            return Response<PlatformStatisticsDTOs>.Fail("Failed to retrieve platform statistics.", HttpStatusCode.InternalServerError);
        }
    }
}
