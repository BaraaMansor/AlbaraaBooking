namespace AlbaraaBooking.Domain.Bookings;

/// <summary>
/// The single source of truth for what "overlap" means. Windows are half-open
/// [Start, End): two windows overlap only when each starts before the other ends.
/// Back-to-back bookings (one ends exactly when the next begins) do not overlap.
/// </summary>
public static class BookingOverlap
{
    /// <summary>
    /// Returns true when the two time windows overlap under the half-open rule.
    /// </summary>
    public static bool Overlaps(
        DateTime aStart, DateTime aEnd,
        DateTime bStart, DateTime bEnd)
    {
        return aStart < bEnd && bStart < aEnd;
    }

    /// <summary>
    /// Returns true when the given window overlaps an existing active booking on the
    /// same resource. Cancelled bookings are ignored, so a freed slot can be rebooked.
    /// </summary>
    public static bool OverlapsExisting(Booking existing, DateTime start, DateTime end)
    {
        if (!existing.IsActive)
            return false;

        return Overlaps(existing.StartDateTime, existing.EndDateTime, start, end);
    }
}
