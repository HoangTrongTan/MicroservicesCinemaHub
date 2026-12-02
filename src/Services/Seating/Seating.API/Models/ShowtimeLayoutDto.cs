namespace Seating.API.Models;
public enum ShowtimeStatus
{
    Scheduled,
    Cancelled
}
public record ShowtimeLayoutDto(
    Guid ShowtimeId,
    Guid MovieId,
    Guid AuditoriumId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    decimal BasePrice,
    ShowtimeStatus Status,
    List<SeatLayoutItem> Seats
)
{
    public bool IsCancelled => Status == ShowtimeStatus.Cancelled;
};

public record SeatLayoutItem(
  string SeatCode,
  string Row,
  int Column,
  SeatType Type,
  string? PairSeatCode = null
);