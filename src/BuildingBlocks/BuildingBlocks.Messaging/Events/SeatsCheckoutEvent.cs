namespace BuildingBlocks.Messaging.Events;

public record CheckedOutSeatItem (
    string SeatCode,
    string SeatType,
    decimal OriginalPrice,
    decimal FinalPrice
);

public record SeatsCheckoutEvent (
    Guid BookingId,
    Guid ShowtimeId,
    Guid CustomerId,
    Guid MovieId,
    Guid AuditoriumId,
    DateTimeOffset StartTime,
    List<CheckedOutSeatItem> Seats,
    decimal TotalAmount,
    decimal DiscountAmount,
    string? VoucherCode
) : IntegrationEvent;