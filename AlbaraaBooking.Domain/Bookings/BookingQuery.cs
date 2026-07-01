namespace AlbaraaBooking.Domain.Bookings;

/// <summary>
/// Filters for listing the bookings of a single resource. From/To are an optional
/// UTC window; a booking is included when it overlaps that window. Cancelled bookings
/// are hidden unless asked for.
/// </summary>
public record BookingQuery
{
    public required string ResourceId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public bool IncludeCancelled { get; init; }
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
}

/// <summary>
/// A single page of results plus the total count, so a client can build pagination.
/// </summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
