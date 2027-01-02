namespace BuildingBlocks.Messaging.Events;

public record BookingConfirmedIntegrationEvent(
    Guid BookingId,
    string BookingCode,
    Guid ShowtimeId,
    Guid CustomerId,
    string CustomerEmail,
    DateTimeOffset ShowtimeStart,
    decimal TotalAmount,
    string Currency,
    List<string> SeatCodes) : IntegrationEvent;

public record BookingCancelledIntegrationEvent(
    Guid BookingId,
    string BookingCode,
    Guid ShowtimeId,
    Guid CustomerId,
    string CustomerEmail,
    List<string> SeatCodes,
    decimal RefundedAmount,
    string Currency,
    string Reason) : IntegrationEvent;

public record BookingExpiredIntegrationEvent(
    Guid BookingId,
    Guid ShowtimeId,
    Guid CustomerId,
    List<string> SeatCodes) : IntegrationEvent;
