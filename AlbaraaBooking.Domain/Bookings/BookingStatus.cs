namespace AlbaraaBooking.Domain.Bookings;

/// <summary>
/// Lifecycle state of a booking. We soft-delete, so a cancelled booking is kept
/// for history but is treated as "not occupying the slot" everywhere else.
/// </summary>
public enum BookingStatus
{
    Active = 0,
    Cancelled = 1
}
