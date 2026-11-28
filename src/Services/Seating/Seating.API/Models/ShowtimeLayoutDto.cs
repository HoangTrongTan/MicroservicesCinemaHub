namespace Seating.API.Models;

public record ShowtimeLayoutDto(
    Guid ShowtimeId,
    Guid MovieId,
    Guid AuditoriumId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    decimal BasePrice,
    string Status,
    List<SeatLayoutItem> Seats
);

public record SeatLayoutItem(
  string SeatCode,
  string Row,
  int Column,
  SeatType Type,
  string? PairSeatCode = null
);