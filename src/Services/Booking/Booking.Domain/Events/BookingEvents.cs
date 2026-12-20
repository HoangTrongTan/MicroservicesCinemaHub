namespace Booking.Domain.Events;

public sealed record BookingCreatedEvent(
    BookingId BookingId,
    CustomerId CustomerId,
    ShowtimeId ShowtimeId,
    Money TotalAmount,
    IReadOnlyList<string> SeatCodes) : DomainEvent;

public sealed record BookingConfirmedEvent(
    BookingId BookingId,
    CustomerId CustomerId,
    ShowtimeId ShowtimeId,
    IReadOnlyList<string> SeatCodes) : DomainEvent;

public sealed record BookingCancelledEvent(
    BookingId BookingId,
    CustomerId CustomerId,
    ShowtimeId ShowtimeId,
    IReadOnlyList<string> SeatCodes,
    Money RefundedAmount,
    string Reason) : DomainEvent;

public sealed record BookingExpiredEvent(
    BookingId BookingId,
    ShowtimeId ShowtimeId,
    CustomerId CustomerId,
    IReadOnlyList<string> SeatCodes) : DomainEvent;