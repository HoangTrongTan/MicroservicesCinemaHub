namespace BuildingBlocks.Messaging.Events;

public record BookingConfirmedIntegrationEvent(
    Guid BookingId,
    Guid ShowtimeId,
    Guid CustomerId,
    List<string> SeatCodes) : IntegrationEvent;

public record BookingCancelledIntegrationEvent(
    Guid BookingId,
    Guid ShowtimeId,
    Guid CustomerId,
    List<string> SeatCodes,
    decimal RefundedAmount,
    string Currency,
    string Reason) : IntegrationEvent;

public record BookingExpiredIntegrationEvent(
    Guid BookingId,
    Guid ShowtimeId,
    Guid CustomerId,
    List<string> SeatCodes) : IntegrationEvent;
