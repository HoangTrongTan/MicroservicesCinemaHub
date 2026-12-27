namespace Payment.API.Features.RefundPayment;

public class RefundOnBookingCancelledConsumer
    (PaymentDbContext dbContext,
    ILogger<RefundOnBookingCancelledConsumer> logger,
    TimeProvider timeProvider)
    : IConsumer<BookingCancelledIntegrationEvent>
{
    public async Task Consume(ConsumeContext<BookingCancelledIntegrationEvent> context)
    {
        var msg = context.Message;

        if (msg.RefundedAmount <= 0)
        {
            logger.LogInformation(
                "ℹ️ Booking {BookingId} hủy nhưng tiền hoàn = 0 ({Reason}) -> Không cần hoàn tiền.",
                msg.BookingId, msg.Reason);

            return;
        }

        var payment = await dbContext.Payments
            .FirstOrDefaultAsync(p => p.BookingId == msg.BookingId && p.Status == PaymentStatus.Succeeded, context.CancellationToken);

        if (payment is null)
        {
            logger.LogWarning(
                "⚠️ Không tìm thấy giao dịch Succeeded cho Booking {BookingId} (có thể đã hoàn tiền trước đó).",
                msg.BookingId);

            return;
        }

        payment.Status = PaymentStatus.Refunded;
        payment.RefundedAmount = Math.Min(msg.RefundedAmount, payment.Amount);
        payment.RefundedAt = timeProvider.GetUtcNow();

        await context.Publish(new PaymentRefundedEvent(
            msg.BookingId, payment.Id, payment.RefundedAmount, payment.RefundedAt.Value), context.CancellationToken);

        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "💸 Đã hoàn {RefundAmount} {Currency} cho Booking {BookingId} (PaymentId={PaymentId})!",
            payment.RefundedAmount, payment.Currency, msg.BookingId, payment.Id);
    }
}