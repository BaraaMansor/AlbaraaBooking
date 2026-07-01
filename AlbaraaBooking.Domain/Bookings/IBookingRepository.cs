namespace AlbaraaBooking.Domain.Bookings;

/// <summary>
/// Persistence boundary for bookings. Kept in the domain so the core code depends
/// on an abstraction rather than EF Core directly.
/// </summary>
public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a page of bookings for a resource, filtered and sorted per the query.
    /// </summary>
    Task<PagedResult<Booking>> QueryAsync(BookingQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the active bookings on a resource whose window overlaps the given one.
    /// Cancelled bookings are ignored so a freed slot can be rebooked.
    /// </summary>
    Task<IReadOnlyList<Booking>> GetActiveOverlappingAsync(
        string resourceId,
        DateTime startDateTime,
        DateTime endDateTime,
        CancellationToken cancellationToken = default);

    Task AddAsync(Booking booking, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
