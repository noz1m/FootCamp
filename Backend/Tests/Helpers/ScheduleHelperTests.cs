using Domain.Entities;
using Infrastructure.Helpers;

namespace Tests.Helpers;

public class ScheduleHelperTests
{
    // 2026-12-07 — понедельник
    private static readonly DateOnly Monday = new(2026, 12, 7);

    private static DateTime At(DateOnly date, int hour, int minute = 0) =>
        DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(hour, minute)), DateTimeKind.Utc);

    private static StadiumSchedule Day(DayOfWeek day, int open, int close) => new()
    {
        Id = Guid.NewGuid(),
        DayOfWeek = (int)day,
        OpenTime = new TimeOnly(open, 0),
        CloseTime = new TimeOnly(close, 0)
    };

    [Fact]
    public void ToUtc_Unspecified_IsTreatedAsUtcWithoutShift()
    {
        var value = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Unspecified);

        var result = ScheduleHelper.ToUtc(value);

        Assert.Equal(DateTimeKind.Utc, result.Kind);
        Assert.Equal(value.Ticks, result.Ticks);
    }

    [Fact]
    public void ToUtc_Utc_IsReturnedAsIs()
    {
        var value = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        Assert.Equal(value, ScheduleHelper.ToUtc(value));
    }

    [Fact]
    public void GetOpeningIntervals_NoSchedule_IsOpenAllDay()
    {
        var intervals = ScheduleHelper.GetOpeningIntervals([], Monday);

        var single = Assert.Single(intervals);
        Assert.Equal(At(Monday, 0), single.Open);
        Assert.Equal(At(Monday, 0).AddDays(1), single.Close);
    }

    [Fact]
    public void GetOpeningIntervals_ReturnsOnlyMatchingDay()
    {
        var schedules = new List<StadiumSchedule>
        {
            Day(DayOfWeek.Monday, 8, 22),
            Day(DayOfWeek.Tuesday, 10, 20)
        };

        var intervals = ScheduleHelper.GetOpeningIntervals(schedules, Monday);

        var single = Assert.Single(intervals);
        Assert.Equal(At(Monday, 8), single.Open);
        Assert.Equal(At(Monday, 22), single.Close);
    }

    [Fact]
    public void GetOpeningIntervals_DayWithoutSchedule_IsClosed()
    {
        var schedules = new List<StadiumSchedule> { Day(DayOfWeek.Tuesday, 10, 20) };

        Assert.Empty(ScheduleHelper.GetOpeningIntervals(schedules, Monday));
    }

    [Fact]
    public void GetOpeningIntervals_CloseAtMidnight_MeansEndOfDay()
    {
        var schedules = new List<StadiumSchedule> { Day(DayOfWeek.Monday, 18, 0) };

        var single = Assert.Single(ScheduleHelper.GetOpeningIntervals(schedules, Monday));
        Assert.Equal(At(Monday, 0).AddDays(1), single.Close);
    }

    [Theory]
    [InlineData(8, 10, true)]    // ровно с открытия
    [InlineData(20, 22, true)]   // ровно до закрытия
    [InlineData(7, 9, false)]    // начинается до открытия
    [InlineData(21, 23, false)]  // заканчивается после закрытия
    public void IsWithinSchedule_ChecksWorkingHours(int startHour, int endHour, bool expected)
    {
        var schedules = new List<StadiumSchedule> { Day(DayOfWeek.Monday, 8, 22) };

        var result = ScheduleHelper.IsWithinSchedule(schedules, At(Monday, startHour), At(Monday, endHour));

        Assert.Equal(expected, result);
    }

    [Fact]
    public void IsWithinSchedule_BookingUntilMidnight_IsAllowed()
    {
        var schedules = new List<StadiumSchedule> { Day(DayOfWeek.Monday, 18, 0) };

        Assert.True(ScheduleHelper.IsWithinSchedule(schedules, At(Monday, 22), At(Monday, 0).AddDays(1)));
    }

    [Fact]
    public void GetOpenHours_SumsHoursAcrossDays()
    {
        var schedules = new List<StadiumSchedule>
        {
            Day(DayOfWeek.Monday, 8, 22),   // 14 ч
            Day(DayOfWeek.Tuesday, 10, 20)  // 10 ч
        };

        var hours = ScheduleHelper.GetOpenHours(schedules, At(Monday, 0), At(Monday.AddDays(1), 23));

        Assert.Equal(24, hours);
    }

    [Fact]
    public void GetOpenHours_ClipsToRequestedRange()
    {
        var schedules = new List<StadiumSchedule> { Day(DayOfWeek.Monday, 8, 22) };

        var hours = ScheduleHelper.GetOpenHours(schedules, At(Monday, 12), At(Monday, 15));

        Assert.Equal(3, hours);
    }

    [Theory]
    [InlineData(100, 0, 100)]
    [InlineData(100, 10, 90)]
    [InlineData(99.99, 15, 84.99)]
    [InlineData(100, 100, 0)]
    [InlineData(100, 150, 0)]  // больше 100% не уходит в минус
    [InlineData(100, -5, 100)] // отрицательная скидка игнорируется
    public void ApplyDiscount_CalculatesPrice(decimal price, int discount, decimal expected)
    {
        Assert.Equal(expected, ScheduleHelper.ApplyDiscount(price, discount));
    }
}
