using Microsoft.AspNetCore.Mvc;

namespace AlbaraaBooking.API.Bookings;

[ApiController]
[Route("api/bookings")]
public class BookingsController : ControllerBase
{
    private readonly BookingService _service;

    public BookingsController(BookingService service)
    {
        _service = service;
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var outcome = await _service.CreateAsync(request, cancellationToken);

        return outcome.Status switch
        {
            CreateStatus.Created => CreatedAtAction(
                nameof(GetById),
                new { id = outcome.Booking!.Id },
                BookingResponse.From(outcome.Booking)),
            CreateStatus.Invalid => Problem(detail: outcome.Error, statusCode: StatusCodes.Status400BadRequest),
            CreateStatus.Conflict => Problem(detail: outcome.Error, statusCode: StatusCodes.Status409Conflict),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var booking = await _service.GetByIdAsync(id, cancellationToken);
        return booking is null ? NotFound() : Ok(BookingResponse.From(booking));
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var cancelled = await _service.CancelAsync(id, cancellationToken);
        return cancelled ? NoContent() : NotFound();
    }
}
