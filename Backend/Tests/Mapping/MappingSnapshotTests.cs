using System.Collections;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.DTOs.BlockedTimeDTOs;
using Domain.DTOs.BookingDTOs;
using Domain.DTOs.ComputerClubDTOs;
using Domain.DTOs.FavoriteDTOs;
using Domain.DTOs.MatchDTOs;
using Domain.DTOs.MatchRequestDTOs;
using Domain.DTOs.NotificationDTOs;
using Domain.DTOs.PaymentDTOs;
using Domain.DTOs.ReportDTOs;
using Domain.DTOs.ReviewDTOs;
using Domain.DTOs.SportTypeDTOs;
using Domain.DTOs.StadiumAmenityDTOs;
using Domain.DTOs.StadiumDTOs;
using Domain.DTOs.StadiumPhotoDTOs;
using Domain.DTOs.StadiumScheduleDTOs;
using Domain.DTOs.SupportedGameDTOs;
using Domain.DTOs.SystemLogDTOs;
using Domain.DTOs.TournamentDTOs;
using Domain.DTOs.UserDTOs;
using Domain.DTOs.WorkstationDTOs;
using Domain.Entities;
using Tests.TestSupport;

namespace Tests.Mapping;

// Контрактные тесты маппинга. Снимки в Snapshots/ сняты с AutoMapper до перехода на Mapster —
// тест гарантирует, что результат маппинга не изменился. Обновить снимки после осознанного
// изменения маппинга: UPDATE_MAPPING_SNAPSHOTS=1 dotnet test --filter MappingSnapshotTests
public class MappingSnapshotTests
{
    public static readonly (Type Source, Type Destination, bool IsUpdate)[] Pairs =
    [
        (typeof(CreateStadiumDTOs), typeof(Stadium), false),
        (typeof(UpdateStadiumDTOs), typeof(Stadium), true),
        (typeof(Stadium), typeof(GetStadiumDTOs), false),
        (typeof(CreateSportTypeDTOs), typeof(SportType), false),
        (typeof(UpdateSportTypeDTOs), typeof(SportType), true),
        (typeof(SportType), typeof(GetSportTypeDTOs), false),
        (typeof(CreateStadiumScheduleDTOs), typeof(StadiumSchedule), false),
        (typeof(StadiumSchedule), typeof(GetStadiumScheduleDTOs), false),
        (typeof(CreateStadiumAmenityDTOs), typeof(StadiumAmenity), false),
        (typeof(UpdateStadiumAmenityDTOs), typeof(StadiumAmenity), true),
        (typeof(StadiumAmenity), typeof(GetStadiumAmenityDTOs), false),
        (typeof(CreateBlockedTimeDTOs), typeof(BlockedTime), false),
        (typeof(BlockedTime), typeof(GetBlockedTimeDTOs), false),
        (typeof(Favorite), typeof(GetFavoriteDTOs), false),
        (typeof(Notification), typeof(GetNotificationDTOs), false),
        (typeof(CreateReportDTOs), typeof(Report), false),
        (typeof(Report), typeof(GetReportDTOs), false),
        (typeof(SystemLog), typeof(GetSystemLogDTOs), false),
        (typeof(CreateComputerClubDTOs), typeof(Stadium), false),
        (typeof(UpdateComputerClubDTOs), typeof(Stadium), true),
        (typeof(Stadium), typeof(GetComputerClubDTOs), false),
        (typeof(CreateWorkstationDTOs), typeof(PCWorkstation), false),
        (typeof(UpdateWorkstationDTOs), typeof(PCWorkstation), true),
        (typeof(PCWorkstation), typeof(GetWorkstationDTOs), false),
        (typeof(CreateSupportedGameDTOs), typeof(SupportedGame), false),
        (typeof(SupportedGame), typeof(GetSupportedGameDTOs), false),
        (typeof(Tournament), typeof(GetTournamentDTOs), false),
        (typeof(TournamentMatch), typeof(GetTournamentMatchDTOs), false),
        (typeof(CreateStadiumPhotoDTOs), typeof(StadiumPhoto), false),
        (typeof(StadiumPhoto), typeof(GetStadiumPhotoDTOs), false),
        (typeof(CreateBookingDTOs), typeof(Booking), false),
        (typeof(UpdateBookingDTOs), typeof(Booking), true),
        (typeof(Booking), typeof(GetBookingDTOs), false),
        (typeof(CreateReviewDTOs), typeof(Review), false),
        (typeof(UpdateReviewDTOs), typeof(Review), true),
        (typeof(Review), typeof(GetReviewDTOs), false),
        (typeof(CreatePaymentDTOs), typeof(Payment), false),
        (typeof(UpdatePaymentDTOs), typeof(Payment), true),
        (typeof(Payment), typeof(GetPaymentDTOs), false),
        (typeof(CreateMatchDTOs), typeof(Match), false),
        (typeof(UpdateMatchDTOs), typeof(Match), true),
        (typeof(Match), typeof(GetMatchDTOs), false),
        (typeof(CreateMatchRequestDTOs), typeof(MatchRequest), false),
        (typeof(UpdateMatchRequestDTOs), typeof(MatchRequest), true),
        (typeof(MatchRequest), typeof(GetMatchRequestDTOs), false),
        (typeof(UpdateUserDTO), typeof(ApplicationUser), true),
        (typeof(ApplicationUser), typeof(GetUserDTO), false),
        (typeof(ApplicationUser), typeof(UserSearchDTO), false)
    ];

    public static IEnumerable<object[]> Cases() =>
        Pairs.Select((p, i) => new object[] { i, $"{p.Source.Name}->{p.Destination.Name}" });

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string SnapshotDir([System.Runtime.CompilerServices.CallerFilePath] string path = "") =>
        Path.Combine(Path.GetDirectoryName(path)!, "Snapshots");

    [Theory]
    [MemberData(nameof(Cases))]
    public void Mapping_MatchesSnapshot(int index, string name)
    {
        var (source, destination, isUpdate) = Pairs[index];
        var actual = Render(source, destination, isUpdate);

        var file = Path.Combine(SnapshotDir(), $"{index:D2}_{name.Replace("->", "_to_")}.json");
        if (Environment.GetEnvironmentVariable("UPDATE_MAPPING_SNAPSHOTS") == "1")
        {
            Directory.CreateDirectory(SnapshotDir());
            File.WriteAllText(file, actual);
            return;
        }

        Assert.True(File.Exists(file), $"Snapshot not found: {file}");
        Assert.Equal(File.ReadAllText(file).ReplaceLineEndings(), actual.ReplaceLineEndings());
    }

    private static string Render(Type source, Type destination, bool isUpdate)
    {
        var mapper = TestFactory.Mapper;
        var sb = new StringBuilder();

        void Section(string title, Func<object?> run)
        {
            sb.AppendLine($"### {title}");
            try { sb.AppendLine(JsonSerializer.Serialize(run(), destination, Json)); }
            catch (Exception ex) { sb.AppendLine($"EXCEPTION {ex.GetBaseException().GetType().Name}"); }
        }

        Section("full", () => mapper.Map(Filler.Create(source, seed: 1, withNulls: false), source, destination));
        Section("nulls", () => mapper.Map(Filler.Create(source, seed: 1, withNulls: true), source, destination));

        if (isUpdate)
        {
            // обновление существующего объекта: null в источнике не должен затирать значения
            Section("dest-before", () => Filler.Create(destination, seed: 3, withNulls: false, scalarsOnly: true));
            Section("update-nulls", () =>
                mapper.Map(Filler.Create(source, seed: 2, withNulls: true), Filler.Create(destination, seed: 3, withNulls: false, scalarsOnly: true), source, destination));
            Section("update-full", () =>
                mapper.Map(Filler.Create(source, seed: 2, withNulls: false), Filler.Create(destination, seed: 3, withNulls: false, scalarsOnly: true), source, destination));
        }

        // CreatedAt = DateTime.UtcNow из инициализаторов сущностей: тестовые даты без долей секунды,
        // поэтому всё с долями секунды — «текущее время»
        var text = System.Text.RegularExpressions.Regex.Replace(
            sb.ToString(), @"""\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d+Z""", "\"<now>\"");

        // случайные GUID из конструктора IdentityUser (Id, SecurityStamp, ConcurrencyStamp);
        // GUID генератора всегда начинаются с 0000
        return System.Text.RegularExpressions.Regex.Replace(
            text, @"""(?!0000)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}""", "\"<guid>\"");
    }
}

// Детерминированно заполняет объект: значения зависят от имени свойства и seed, вложенные объекты — до глубины 2
internal static class Filler
{
    private static readonly DateTime BaseDate = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

    public static object Create(Type type, int seed, bool withNulls, bool scalarsOnly = false) =>
        CreateObject(type, seed, withNulls, scalarsOnly, depth: 0)!;

    private static int Hash(string s, int seed)
    {
        unchecked
        {
            var h = 17 + seed * 31;
            foreach (var c in s) h = h * 31 + c;
            return Math.Abs(h % 997) + 1;
        }
    }

    private static object? CreateObject(Type type, int seed, bool withNulls, bool scalarsOnly, int depth)
    {
        var obj = Activator.CreateInstance(type)!;
        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                     .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
                     .OrderBy(p => p.Name, StringComparer.Ordinal))
        {
            var value = CreateValue(prop.PropertyType, prop.Name, seed, withNulls, scalarsOnly, depth, IsNullable(prop));
            prop.SetValue(obj, value);
        }
        return obj;
    }

    private static bool IsNullable(PropertyInfo prop)
    {
        if (Nullable.GetUnderlyingType(prop.PropertyType) != null) return true;
        if (prop.PropertyType.IsValueType) return false;
        return new NullabilityInfoContext().Create(prop).WriteState == NullabilityState.Nullable;
    }

    private static object? CreateValue(Type type, string name, int seed, bool withNulls, bool scalarsOnly, int depth, bool nullable)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
            return withNulls ? null : CreateValue(underlying, name, seed, withNulls, scalarsOnly, depth, false);

        var h = Hash(name, seed);
        if (type == typeof(string)) return withNulls && nullable ? null : $"{name}_{seed}";
        if (type == typeof(int)) return h % 50;
        if (type == typeof(long)) return (long)h;
        if (type == typeof(short)) return (short)(h % 100);
        if (type == typeof(double)) return h / 10.0;
        if (type == typeof(float)) return h / 10f;
        if (type == typeof(decimal)) return h / 10m;
        if (type == typeof(bool)) return h % 2 == 0;
        if (type == typeof(Guid)) return new Guid(h, (short)seed, 0, new byte[8]);
        if (type == typeof(DateTime)) return BaseDate.AddHours(h);
        if (type == typeof(DateTimeOffset)) return new DateTimeOffset(BaseDate.AddHours(h));
        if (type == typeof(DateOnly)) return DateOnly.FromDateTime(BaseDate.AddDays(h % 30));
        if (type == typeof(TimeOnly)) return new TimeOnly(h % 24, 0);
        if (type == typeof(TimeSpan)) return TimeSpan.FromMinutes(h);
        if (type.IsEnum) return Enum.GetValues(type).GetValue(0);
        if (type == typeof(byte[])) return null;

        // коллекции
        var elementType = type.IsArray ? type.GetElementType()
            : type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type) ? type.GetGenericArguments()[0] : null;
        if (elementType != null)
        {
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
            var isScalar = elementType.IsValueType || elementType == typeof(string);
            var count = scalarsOnly && !isScalar ? 0 : depth >= 2 && !isScalar ? 0 : withNulls && !isScalar ? 0 : 2;
            for (var i = 0; i < count; i++)
                list.Add(CreateValue(elementType, $"{name}[{i}]", seed + i, withNulls, scalarsOnly, depth + 1, false));
            if (type.IsArray)
            {
                var array = Array.CreateInstance(elementType, list.Count);
                list.CopyTo(array, 0);
                return array;
            }
            return type.IsInterface || type.IsAbstract ? list : list;
        }

        // вложенные сущности
        if (type.IsClass && type.GetConstructor(Type.EmptyTypes) != null)
        {
            // глубина 3 согласована с коллекциями (элементы создаются при depth < 2) — в списках не бывает null
            if (scalarsOnly || depth >= 3 || withNulls) return null;
            return CreateObject(type, seed, withNulls, scalarsOnly, depth + 1);
        }

        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}
