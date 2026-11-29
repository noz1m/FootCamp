using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Infrastructure.Helpers;

/// <summary>
/// Сериализует запись броней одного объекта: «проверить, что слот свободен» и «вставить бронь» выполняются
/// под одной блокировкой. Без неё параллельные запросы на один слот оба проходят проверку и создают двойную бронь
/// (воспроизводилось 25 одновременными POST /api/bookings).
/// </summary>
public interface IVenueBookingLock
{
    /// <summary>Берёт блокировку объекта до CommitAsync / Dispose (Dispose без Commit — откат).</summary>
    Task<IVenueLockHandle> AcquireAsync(Guid stadiumId, CancellationToken ct = default);
}

public interface IVenueLockHandle : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}

/// <summary>
/// PostgreSQL: транзакция + pg_advisory_xact_lock(ключ объекта). Блокировка снимается при commit/rollback,
/// работает между несколькими экземплярами API. Брони разных объектов друг друга не ждут.
/// </summary>
public sealed class PostgresVenueBookingLock(DataContext context) : IVenueBookingLock
{
    // Пространство ключей advisory-локов бронирования (чтобы не пересечься с другими возможными локами)
    private const long KeySpace = 0x5354_4844_4200_0000; // "STHDB"

    public async Task<IVenueLockHandle> AcquireAsync(Guid stadiumId, CancellationToken ct = default)
    {
        // Не Postgres (например, InMemory) или уже внутри внешней транзакции — блокировку не берём
        if (!context.Database.IsNpgsql() || context.Database.CurrentTransaction != null)
            return NoopVenueBookingLock.Handle;

        var tx = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var key = LockKey(stadiumId);
            await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", ct);
            return new TransactionHandle(tx);
        }
        catch
        {
            await tx.DisposeAsync();
            throw;
        }
    }

    internal static long LockKey(Guid id)
    {
        var bytes = id.ToByteArray();
        return KeySpace ^ BitConverter.ToInt64(bytes, 0) ^ BitConverter.ToInt64(bytes, 8);
    }

    private sealed class TransactionHandle(IDbContextTransaction tx) : IVenueLockHandle
    {
        public Task CommitAsync(CancellationToken ct = default) => tx.CommitAsync(ct);
        public ValueTask DisposeAsync() => tx.DisposeAsync(); // без Commit — откат и снятие блокировки
    }
}

/// <summary>Без блокировки — для юнит-тестов и провайдеров без advisory-локов.</summary>
public sealed class NoopVenueBookingLock : IVenueBookingLock
{
    public static readonly NoopVenueBookingLock Instance = new();
    internal static readonly IVenueLockHandle Handle = new NoopHandle();

    public Task<IVenueLockHandle> AcquireAsync(Guid stadiumId, CancellationToken ct = default) => Task.FromResult(Handle);

    private sealed class NoopHandle : IVenueLockHandle
    {
        public Task CommitAsync(CancellationToken ct = default) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
