using System.ComponentModel.DataAnnotations;
using AlbaraaBooking.Domain.Bookings;

namespace AlbaraaBooking.API.Bookings;

/// <summary>
/// Request body for creating a booking. Times are UTC; a value without an
/// explicit offset is treated as UTC.
/// </summary>
public record CreateBookingRequest
{
    [Required]
    public string ResourceId { get; init; } = string.Empty;

    [Required]
    public string UserId { get; init; } = string.Empty;

    [Required]
    public DateTime StartDateTime { get; init; }

    [Required]
    public DateTime EndDateTime { get; init; }
}

/// <summary>
/// Query-string filters for listing a resource's bookings.
/// </summary>
public record GetBookingsQuery
{
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public bool IncludeCancelled { get; init; }
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
}

/// <summary>
/// One page of bookings plus the totals needed to paginate.
/// </summary>
public record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

/// <summary>
/// Booking as returned to clients.
/// </summary>
public record BookingResponse
{
    public Guid Id { get; init; }
    public string ResourceId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
    public DateTime StartDateTime { get; init; }
    public DateTime EndDateTime { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? CancelledAt { get; init; }

    public static BookingResponse From(Booking booking) => new()
    {
        Id = booking.Id,
        ResourceId = booking.ResourceId,
        UserId = booking.UserId,
        StartDateTime = booking.StartDateTime,
        EndDateTime = booking.EndDateTime,
        Status = booking.Status.ToString(),
        CreatedAt = booking.CreatedAt,
        CancelledAt = booking.CancelledAt
    };
}
