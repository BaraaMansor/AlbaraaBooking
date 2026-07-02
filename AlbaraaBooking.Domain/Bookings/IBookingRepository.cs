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
    /// Atomically checks for an overlapping active booking and inserts the new one if
    /// the slot is free. Runs inside a serializable transaction so two racing callers
    /// cannot both succeed. Returns false when the slot is already taken.
    /// </summary>
    Task<bool> TryAddWithoutOverlapAsync(Booking booking, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
