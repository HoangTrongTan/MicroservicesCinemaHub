namespace Seating.API.Models;

public record SeatHold(
    Guid ShowtimeId,
    Guid CustomerId,
    List<string> SeatCodes,
    DateTimeOffset ExpiresAt
);