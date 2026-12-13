namespace Booking.Application.Bookings.EventHandlers.Domain;

internal class BookingCreatedDomainEventHandler
    (ILogger<BookingCreatedDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<BookingCreatedEvent>>
{
    public Task Handle(DomainEventNotification<BookingCreatedEvent> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;

        logger.LogInformation(
            "🎟️ [Domain Event] BookingCreated: Id={BookingId}, Total={Amount} {Currency}, Seats=[{Seats}]",
            e.BookingId, e.TotalAmount.Amount, e.TotalAmount.Currency, e.SeatCodes);

        // Bước 5: Móc vào đây để khởi động Payment Saga qua Transactional Outbox!;
        return Task.CompletedTask;
    }
}

internal class BookingCancelledDomainEventHandler
    (ILogger<BookingCancelledDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<BookingCancelledEvent>>
{
    public Task Handle(DomainEventNotification<BookingCancelledEvent> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;

        logger.LogInformation(
            "❌ [Domain Event] BookingCancelled: Id={BookingId}, Refund={Refund} {Currency}, Reason={Reason}",
            e.BookingId.Value, e.RefundedAmount.Amount, e.RefundedAmount.Currency, e.Reason);

        // Bước 5: Bắn BookingCancelled IntergrationEvent để Seating.API nhả ghế + Payment.API hoàn tiền
        return Task.CompletedTask;
    }
}