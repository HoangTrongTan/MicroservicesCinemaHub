namespace Booking.Domain.Events;

public sealed record BookingCreatedEvent(
    BookingId BookingId,
    CustomerId CustomerId,
    ShowtimeId ShowtimeId,
    Money TotalAmount,
    IReadOnlyList<string> SeatCodes) : DomainEvent;

public sealed record BookingConfirmedEvent(
    BookingId BookingId,
    string BookingCode,
    CustomerId CustomerId,
    ShowtimeId ShowtimeId,
    DateTimeOffset ShowtimeStart,
    Money TotalAmount,
    IReadOnlyList<string> SeatCodes) : DomainEvent;

public sealed record BookingCancelledEvent(
    BookingId BookingId,
    string BookingCode,
    CustomerId CustomerId,
    ShowtimeId ShowtimeId,
    IReadOnlyList<string> SeatCodes,
    Money RefundedAmount,
    string Reason) : DomainEvent;
