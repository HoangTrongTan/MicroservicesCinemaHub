namespace Seating.API.Models;

public class ShowtimeBookedSeats
{
    public Guid Id { get; set; }
    public Dictionary<string, BookedSeatDetail> BookedSeats { get; set; } = [];
}

public record BookedSeatDetail(
    string SeatCode,
    Guid BookingId,
    Guid CustomerId,
    DateTimeOffset BookedAt
);