using Domain.Entities;
using Infrastructure.Helpers;

namespace Tests.Helpers;

// ScheduleHelper.TimeZone — статическое поле: эти тесты не должны идти параллельно с остальными
[CollectionDefinition(nameof(TimeZoneCollection), DisableParallelization = true)]
public class TimeZoneCollection;

[Collection(nameof(TimeZoneCollection))]
public sealed class TimeZoneScheduleTests : IDisposable
{
    // 2026-12-07 — понедельник; Ташкент — UTC+5 без перехода на летнее время
    private static readonly DateOnly Monday = new(2026, 12, 7);

    public TimeZoneScheduleTests() => ScheduleHelper.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tashkent");

    public void Dispose() => ScheduleHelper.TimeZone = TimeZoneInfo.Utc;

    private static DateTime Utc(int day, int hour) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    private static List<StadiumSchedule> MondayHours(int open, int close) =>
        [new StadiumSchedule { DayOfWeek = (int)DayOfWeek.Monday, OpenTime = new TimeOnly(open, 0), CloseTime = new TimeOnly(close, 0) }];

    [Fact]
    public void OwnerHours_AreLocalTime()
    {
        // 08:00–23:00 по Ташкенту = 03:00–18:00 UTC
        var interval = Assert.Single(ScheduleHelper.GetOpeningIntervals(MondayHours(8, 23), Monday));

        Assert.Equal(Utc(7, 3), interval.Open);
        Assert.Equal(Utc(7, 18), interval.Close);
    }

    [Theory]
    [InlineData(17, 18, true)]  // 22:00–23:00 местного — последний час
    [InlineData(18, 19, false)] // 23:00–00:00 местного — уже закрыто
    [InlineData(3, 4, true)]    // 08:00–09:00 местного — открытие
    [InlineData(2, 3, false)]   // 07:00–08:00 местного — ещё закрыто
    public void Booking_CheckedAgainstLocalHours(int startUtc, int endUtc, bool expected)
    {
        Assert.Equal(expected, ScheduleHelper.IsWithinSchedule(MondayHours(8, 23), Utc(7, startUtc), Utc(7, endUtc)));
    }

    [Fact]
    public void EarlyMorningLocal_BelongsToLocalDay()
    {
        // 01:00 местного понедельника = 20:00 UTC воскресенья — это всё равно «понедельник»
        Assert.Equal(Monday, ScheduleHelper.LocalDate(Utc(6, 20)));
    }

    [Fact]
    public void LocalDayRange_IsShiftedByOffset()
    {
        var (start, end) = ScheduleHelper.LocalDayRange(Monday);

        Assert.Equal(Utc(6, 19), start);
        Assert.Equal(Utc(7, 19), end);
    }

    [Fact]
    public void NoSchedule_OpenAroundTheLocalClock()
    {
        var interval = Assert.Single(ScheduleHelper.GetOpeningIntervals([], Monday));

        Assert.Equal(Utc(6, 19), interval.Open);
        Assert.Equal(Utc(7, 19), interval.Close);
    }

    [Fact]
    public void OvernightBooking_AllowedForRoundTheClockVenue()
    {
        // 23:00–01:00 местного (18:00–20:00 UTC) у объекта без расписания
        Assert.True(ScheduleHelper.IsWithinSchedule([], Utc(7, 18), Utc(7, 20)));
    }

    [Fact]
    public void OvernightBooking_AllowedWhenScheduleContinuesAfterMidnight()
    {
        List<StadiumSchedule> schedules =
        [
            new() { DayOfWeek = (int)DayOfWeek.Monday, OpenTime = new TimeOnly(18, 0), CloseTime = TimeOnly.MinValue },
            new() { DayOfWeek = (int)DayOfWeek.Tuesday, OpenTime = TimeOnly.MinValue, CloseTime = new TimeOnly(2, 0) }
        ];

        Assert.True(ScheduleHelper.IsWithinSchedule(schedules, Utc(7, 18), Utc(7, 20)));  // 23:00–01:00
        Assert.False(ScheduleHelper.IsWithinSchedule(schedules, Utc(7, 18), Utc(7, 22))); // до 03:00 — закрыто с 02:00
    }

    [Fact]
    public void OvernightBooking_RejectedWhenClosedAtMidnight()
    {
        // пн 08–24, во вторник с 08 — ночью закрыто
        List<StadiumSchedule> schedules =
        [
            new() { DayOfWeek = (int)DayOfWeek.Monday, OpenTime = new TimeOnly(8, 0), CloseTime = TimeOnly.MinValue },
            new() { DayOfWeek = (int)DayOfWeek.Tuesday, OpenTime = new TimeOnly(8, 0), CloseTime = new TimeOnly(23, 0) }
        ];

        Assert.False(ScheduleHelper.IsWithinSchedule(schedules, Utc(7, 18), Utc(7, 20)));
    }
}
