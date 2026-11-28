using Domain.Entities;

namespace Infrastructure.Helpers;

public static class ScheduleHelper
{
    // Часовой пояс платформы (App:TimeZone, по умолчанию Asia/Tashkent): часы работы стадионов, «день» в слотах
    // и статистике — по местному времени. Все моменты времени в БД и API — в UTC.
    public static TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Utc;

    public static DateTime LocalToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeZone);

    public static DateTime UtcToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZone);

    public static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(UtcToLocal(utc));

    // Границы местного календарного дня в UTC
    public static (DateTime StartUtc, DateTime EndUtc) LocalDayRange(DateOnly date) =>
        (LocalToUtc(date.ToDateTime(TimeOnly.MinValue)), LocalToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue)));

    // PostgreSQL (timestamp with time zone) принимает только UTC
    public static DateTime ToUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    // Интервалы работы (в UTC) на местную дату. Если расписание не задано — объект работает круглосуточно.
    // Часы расписания — местное время; CloseTime = 00:00 означает работу до полуночи (конец дня).
    public static List<(DateTime Open, DateTime Close)> GetOpeningIntervals(List<StadiumSchedule> schedules, DateOnly date)
    {
        var dayStartLocal = date.ToDateTime(TimeOnly.MinValue);

        if (schedules.Count == 0)
            return [LocalDayRange(date)];

        return schedules
            .Where(s => s.DayOfWeek == (int)date.DayOfWeek)
            .Select(s =>
            {
                var open = LocalToUtc(dayStartLocal.Add(s.OpenTime.ToTimeSpan()));
                var close = s.CloseTime == TimeOnly.MinValue
                    ? LocalToUtc(dayStartLocal.AddDays(1))
                    : LocalToUtc(dayStartLocal.Add(s.CloseTime.ToTimeSpan()));
                return (open, close);
            })
            .Where(i => i.close > i.open)
            .OrderBy(i => i.open)
            .ToList();
    }

    // Бронь должна целиком попадать в рабочее время. Смежные интервалы соседних дней склеиваются,
    // поэтому ночная бронь (23:00–01:00) у круглосуточного объекта или при расписании «до 24:00» + «с 00:00» допустима.
    public static bool IsWithinSchedule(List<StadiumSchedule> schedules, DateTime start, DateTime end)
    {
        var intervals = new List<(DateTime Open, DateTime Close)>();
        for (var date = LocalDate(start); date <= LocalDate(end); date = date.AddDays(1))
            intervals.AddRange(GetOpeningIntervals(schedules, date));

        var merged = new List<(DateTime Open, DateTime Close)>();
        foreach (var interval in intervals.OrderBy(i => i.Open))
        {
            if (merged.Count > 0 && interval.Open <= merged[^1].Close)
                merged[^1] = (merged[^1].Open, interval.Close > merged[^1].Close ? interval.Close : merged[^1].Close);
            else
                merged.Add(interval);
        }

        return merged.Any(i => i.Open <= start && end <= i.Close);
    }

    public static double GetOpenHours(List<StadiumSchedule> schedules, DateTime from, DateTime to)
    {
        double hours = 0;
        for (var date = LocalDate(from); date <= LocalDate(to); date = date.AddDays(1))
        {
            foreach (var (open, close) in GetOpeningIntervals(schedules, date))
            {
                var start = open < from ? from : open;
                var end = close > to ? to : close;
                if (end > start)
                    hours += (end - start).TotalHours;
            }
        }
        return hours;
    }

    public static decimal ApplyDiscount(decimal price, int discountPercentage)
    {
        if (discountPercentage <= 0)
            return price;

        return Math.Round(price * (100 - Math.Min(discountPercentage, 100)) / 100m, 2);
    }
}
