using System.Data;
using AlbaraaBooking.Domain.Bookings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AlbaraaBooking.Infrastructure.Persistence;

public class EfBookingRepository : IBookingRepository
{
    private readonly BookingDbContext _db;

    public EfBookingRepository(BookingDbContext db)
    {
        _db = db;
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _db.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<PagedResult<Booking>> QueryAsync(
        BookingQuery query,
        CancellationToken cancellationToken = default)
    {
        var bookings = _db.Bookings
            .Where(b => b.ResourceId == query.ResourceId);

        if (!query.IncludeCancelled)
            bookings = bookings.Where(b => b.Status == BookingStatus.Active);

        // Include any booking that overlaps the [From, To) window.
        if (query.From is { } from)
            bookings = bookings.Where(b => b.EndDateTime > from);

        if (query.To is { } to)
            bookings = bookings.Where(b => b.StartDateTime < to);

        var totalCount = await bookings.CountAsync(cancellationToken);

        bookings = query.SortDescending
            ? bookings.OrderByDescending(b => b.StartDateTime)
            : bookings.OrderBy(b => b.StartDateTime);

        var items = await bookings
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Booking>(items, totalCount, query.Page, query.PageSize);
    }

    public async Task<bool> TryAddWithoutOverlapAsync(
        Booking booking,
        CancellationToken cancellationToken = default)
    {
        var connection = (SqliteConnection)_db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        // Wait rather than fail immediately if another writer holds the lock.
        await using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA busy_timeout = 5000;";
            await pragma.ExecuteNonQueryAsync(cancellationToken);
        }

        // deferred: false issues BEGIN IMMEDIATE, taking the write lock up front so a
        // second racing caller blocks here until the first commits and then sees its row.
        var transaction = connection.BeginTransaction(IsolationLevel.Serializable, deferred: false);
        try
        {
            await _db.Database.UseTransactionAsync(transaction, cancellationToken);

            var hasOverlap = await _db.Bookings.AnyAsync(
                b => b.ResourceId == booking.ResourceId
                     && b.Status == BookingStatus.Active
                     && booking.StartDateTime < b.EndDateTime
                     && b.StartDateTime < booking.EndDateTime,
                cancellationToken);

            if (hasOverlap)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        finally
        {
            // Detach the transaction from the context so later queries don't reuse it.
            await _db.Database.UseTransactionAsync(null, cancellationToken);
            await transaction.DisposeAsync();
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
