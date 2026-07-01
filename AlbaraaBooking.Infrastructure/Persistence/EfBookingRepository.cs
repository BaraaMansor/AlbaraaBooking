using AlbaraaBooking.Domain.Bookings;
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

    public async Task<IReadOnlyList<Booking>> GetActiveOverlappingAsync(
        string resourceId,
        DateTime startDateTime,
        DateTime endDateTime,
        CancellationToken cancellationToken = default)
    {
        // Half-open overlap pushed down to the database: start < existing.End && existing.Start < end.
        return await _db.Bookings
            .Where(b => b.ResourceId == resourceId
                        && b.Status == BookingStatus.Active
                        && startDateTime < b.EndDateTime
                        && b.StartDateTime < endDateTime)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        await _db.Bookings.AddAsync(booking, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _db.SaveChangesAsync(cancellationToken);
    }
}
