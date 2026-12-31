namespace Seating.API.Hubs;
public record SeatStatusChangedMessage(
    Guid ShowtimeId,
    List<string> SeatCodes,
    SeatStatus Status, // "Held" | "Booked" | "Available"
    DateTimeOffset UpdatedAt);
public interface ISeatMapClient
{
    Task SeatStatusChanged(SeatStatusChangedMessage message);
}