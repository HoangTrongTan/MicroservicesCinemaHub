namespace Booking.Application.Bookings.EventHandlers.Integration;

public class PaymentRefundedConsumer
    (IApplicationDbContext dbContext,
    ILogger<PaymentRefundedConsumer> logger)
    : IConsumer<PaymentRefundedEvent>
{
    public async Task Consume(ConsumeContext<PaymentRefundedEvent> ctx)
    {
        var msg = ctx.Message;
        var bookingId = BookingId.Of(msg.BookingId);
        var booking = await dbContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId, ctx.CancellationToken);

        if (booking is null || booking.Status != BookingStatus.Cancelled) return;

        booking.MarkAsRefunded(msg.RefundedAt);
        await dbContext.SaveChangesAsync(ctx.CancellationToken);

        logger.LogInformation(
            "💰 Booking {BookingId} đã chuyển sang Refunded ({Amount}đ)!",
            msg.BookingId, booking.RefundedAmount);
    }
}