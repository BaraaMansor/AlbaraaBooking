using AlbaraaBooking.Domain.Bookings;

namespace AlbaraaBooking.API.Bookings;

/// <summary>
/// The outcome of a create attempt, so the controller can pick the right status code
/// without throwing for the expected "slot is taken" case.
/// </summary>
public enum CreateStatus
{
    Created,
    Invalid,
    Conflict
}

public record CreateBookingOutcome(CreateStatus Status, Booking? Booking, string? Error)
{
    public static CreateBookingOutcome Created(Booking booking) => new(CreateStatus.Created, booking, null);
    public static CreateBookingOutcome Invalid(string error) => new(CreateStatus.Invalid, null, error);
    public static CreateBookingOutcome Conflict(string error) => new(CreateStatus.Conflict, null, error);
}

/// <summary>
/// Orchestrates booking use-cases on top of the repository. Keeps the controller thin.
/// </summary>
public class BookingService
{
    private readonly IBookingRepository _repository;

    public BookingService(IBookingRepository repository)
    {
        _repository = repository;
    }

    public async Task<CreateBookingOutcome> CreateAsync(
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        Booking booking;
        try
        {
            booking = Booking.Create(
                request.ResourceId,
                request.UserId,
                request.StartDateTime,
                request.EndDateTime,
                DateTime.UtcNow);
        }
        catch (ArgumentException ex)
        {
            return CreateBookingOutcome.Invalid(ex.Message);
        }

        var overlapping = await _repository.GetActiveOverlappingAsync(
            booking.ResourceId,
            booking.StartDateTime,
            booking.EndDateTime,
            cancellationToken);

        if (overlapping.Count > 0)
            return CreateBookingOutcome.Conflict("The resource is already booked for part of that window.");

        await _repository.AddAsync(booking, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return CreateBookingOutcome.Created(booking);
    }

    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _repository.GetByIdAsync(id, cancellationToken);
    }

    /// <summary>
    /// Soft-cancels a booking. Returns false when no booking with that id exists.
    /// Cancelling an already cancelled booking succeeds (no-op).
    /// </summary>
    public async Task<bool> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var booking = await _repository.GetByIdAsync(id, cancellationToken);
        if (booking is null)
            return false;

        booking.Cancel(DateTime.UtcNow);
        await _repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private const int MaxPageSize = 200;

    public Task<PagedResult<Booking>> GetForResourceAsync(
        string resourceId,
        GetBookingsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Clamp paging so a client cannot ask for page 0 or an unbounded page.
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var domainQuery = new BookingQuery
        {
            ResourceId = resourceId,
            From = query.From,
            To = query.To,
            IncludeCancelled = query.IncludeCancelled,
            SortDescending = query.SortDescending,
            Page = page,
            PageSize = pageSize
        };

        return _repository.QueryAsync(domainQuery, cancellationToken);
    }
}
