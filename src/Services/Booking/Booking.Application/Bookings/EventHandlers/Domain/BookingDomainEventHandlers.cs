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
    (IPublishEndpoint publishEndpoint,
    ILogger<BookingCancelledDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<BookingCancelledEvent>>
{
    public async Task Handle(DomainEventNotification<BookingCancelledEvent> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        var email = $"customer-{e.CustomerId.Value.ToString("N")[..8]}@cinemahub.vn";
        logger.LogInformation(
            "❌ [Domain Event] BookingCancelled: Id={BookingId}, Refund={Refund} {Currency}, Reason={Reason}",
            e.BookingId.Value, e.RefundedAmount.Amount, e.RefundedAmount.Currency, e.Reason);

        await publishEndpoint.Publish(new BookingCancelledIntegrationEvent(
            e.BookingId.Value,
            e.BookingCode,
            e.ShowtimeId.Value,
            e.CustomerId.Value,
            email,
            e.SeatCodes.ToList(),
            e.RefundedAmount.Amount,
            e.RefundedAmount.Currency,
            e.Reason), ct);
    }
}

internal class BookingConfirmedDomainEventHandler
    (IPublishEndpoint publishEndpoint,
    ILogger<BookingConfirmedDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<BookingConfirmedEvent>>
{
    public async Task Handle(DomainEventNotification<BookingConfirmedEvent> notification, CancellationToken cancellationToken)
    {
        var e = notification.DomainEvent;
        //[..8] lấy 8 ký tự đầu
        var email = $"customer-{e.CustomerId.Value.ToString("N")[..8]}@cinemahub.vn";
        logger.LogInformation(
            "✅ [Domain Event] BookingConfirmed: Id={BookingId} -> Đẩy vào Outbox!", e.BookingId.Value);

        // Ghi vào bảng OutBoxMessage chung Transaction với SaveChangeAsync của Booking
        await publishEndpoint.Publish(new BookingConfirmedIntegrationEvent(
            e.BookingId.Value,
            e.BookingCode,
            e.ShowtimeId.Value,
            e.CustomerId.Value,
            email,
            e.ShowtimeStart,
            e.TotalAmount.Amount,
            e.TotalAmount.Currency,
            e.SeatCodes.ToList()));
    }
}
