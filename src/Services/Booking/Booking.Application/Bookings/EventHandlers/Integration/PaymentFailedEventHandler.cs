//namespace Booking.Application.Bookings.EventHandlers.Integration;

//public class PaymentFailedEventHandler
//    (IApplicationDbContext dbContext,
//    ILogger<PaymentFailedEventHandler> logger,
//    RefundPolicyService refundPolicy)
//    : IConsumer<PaymentFailedEvent>
//{
//    public async Task Consume(ConsumeContext<PaymentFailedEvent> context)
//    {
//        var msg = context.Message;
//        var bookingId = BookingId.Of(msg.BookingId);

//        var booking = await dbContext.Bookings
//            .Include(b => b.Items)
//            .FirstOrDefaultAsync(b => b.Id == bookingId, context.CancellationToken);

//        if (booking is null) return;

//        if (booking.Status != BookingStatus.Pending)
//        {
//            logger.LogInformation(
//                "ℹ️ Bỏ qua PaymentFailedEvent vì Booking {BookingCode} hiện đang ở trạng thái {Status}.",
//                booking.Code.Value, booking.Status);
            
//            return;
//        }

//        booking.Cancel($"Thanh toán thất bại: {msg.Reason}", msg.FailedAt, refundPolicy);
//        await dbContext.SaveChangesAsync(context.CancellationToken);

//        logger.LogWarning(
//            "💔 Payment failed -> Đã hủy Booking {BookingCode} và đẩy event nhả ghế sang Seating.API!",
//            booking.Code.Value);
//    }
//}