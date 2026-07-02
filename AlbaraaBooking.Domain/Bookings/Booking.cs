namespace AlbaraaBooking.Domain.Bookings;

public class Booking
{
    public Guid Id { get; private set; }

    public string ResourceId { get; private set; } = string.Empty;

    public string UserId { get; private set; } = string.Empty;

    /// <summary>Inclusive start of the window, stored in UTC.</summary>
    public DateTime StartDateTime { get; private set; }

    /// <summary>Exclusive end of the window, stored in UTC.</summary>
    public DateTime EndDateTime { get; private set; }

    public BookingStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    // Optimistic-concurrency token. SQLite has no native rowversion, so we manage
    // an integer that is bumped on every change and checked on update.
    public int Version { get; private set; }

    /// <summary>Parameterless ctor for EF Core materialization.</summary>
    private Booking() { }

    /// <summary>
    /// Creates a valid, active booking. Times are normalized to UTC.
    /// </summary>
    public static Booking Create(
        string resourceId,
        string userId,
        DateTime startDateTime,
        DateTime endDateTime,
        DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
            throw new ArgumentException("ResourceId is required.", nameof(resourceId));

        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("UserId is required.", nameof(userId));

        var start = ToUtc(startDateTime);
        var end = ToUtc(endDateTime);

        if (end <= start)
            throw new ArgumentException("EndDateTime must be strictly after StartDateTime.", nameof(endDateTime));

        return new Booking
        {
            Id = Guid.NewGuid(),
            ResourceId = resourceId.Trim(),
            UserId = userId.Trim(),
            StartDateTime = start,
            EndDateTime = end,
            Status = BookingStatus.Active,
            CreatedAt = ToUtc(nowUtc)
        };
    }

    public bool IsActive => Status == BookingStatus.Active;

    /// <summary>
    /// Soft-cancels the booking. Cancelling an already cancelled booking is a no-op,
    /// so the operation is safe to retry.
    /// </summary>
    public void Cancel(DateTime nowUtc)
    {
        if (Status == BookingStatus.Cancelled)
            return;

        Status = BookingStatus.Cancelled;
        CancelledAt = ToUtc(nowUtc);
        Version++;
    }

    /// <summary>
    /// Normalizes any incoming DateTime to UTC. Unspecified kinds are
    /// assumed to already be UTC (the contract with the API), local kinds are converted.
    /// </summary>
    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
