//namespace Booking.Application.Bookings.EventHandlers.Integration;

//public class PaymentSucceededEventHandler
//    (ILogger<PaymentSucceededEventHandler> logger,
//    IApplicationDbContext dbContext)
//    : IConsumer<PaymentSucceededEvent>
//{
//    public async Task Consume(ConsumeContext<PaymentSucceededEvent> context)
//    {
//        var msg = context.Message;
//        var bookingId = BookingId.Of(msg.BookingId);

//        // Bắt buộc Include(b => b.Items) vì BookingConfirmedEvent cần danh sách mã ghế
//        var booking = await dbContext.Bookings
//            .Include(b => b.Items)
//            .FirstOrDefaultAsync(b => b.Id == bookingId,context.CancellationToken);

//        if (booking is null)
//        {
//            logger.LogWarning(
//                "⚠️ Nhận PaymentSucceededEvent nhưng không thấy Booking {BookingId}!", msg.BookingId);
//            return;
//        }

//        // Idempotency: Đã confirm trước đó rồi thì bỏ qua
//        if (booking.Status == BookingStatus.Confirmed)
//        {
//            logger.LogInformation(
//                "🔁 Booking {BookingCode} đã Confirmed trước đó.", booking.Code.Value);

//            return;
//        }

//        // Kịch bản kinh điển "Late payment" (khách trả tiền 9:59, đơn vừa bị hủy hoặc quá hạn!)
//        // -> Không nuốt tiền khách! Tái sử dụng BookingCancelledIntergrationEvent để payment.API hoàn tiền 100%
//        if (booking.Status != BookingStatus.Pending || msg.PaidAt > booking.ExpiresAt)
//        {
//            logger.LogError(
//                "🚨 LATE PAYMENT! Booking {BookingCode} đang là {Status} (ExpiresAt={ExpiresAt}) nhưng Payment {PaymentId} vẫn trừ {Amount} {Currency} -> Trigger Auto-Refund!",
//                booking.Code.Value, booking.Status, booking.ExpiresAt, msg.PaymentId, msg.Amount, msg.Currency);

//            await context.Publish(new BookingCancelledIntegrationEvent(
//                booking.Id.Value,
//                booking.ShowtimeId.Value,
//                booking.CustomerId.Value,
//                booking.Items.Select(i => i.SeatCode).ToList(),
//                RefundedAmount: msg.Amount,
//                Currency: msg.Currency,
//                Reason: "Auto-Refund: Thanh toán muộn sau khi đơn đã hết hạn/hủy"), context.CancellationToken);

//            await dbContext.SaveChangesAsync(context.CancellationToken);

//            return;
//        }

//        booking.Confirm(msg.PaidAt);
//        await dbContext.SaveChangesAsync(context.CancellationToken);

//        logger.LogInformation("🎉 Booking {BookingCode} đã CONFIRMED! Đẩy event chốt ghế sang Seating.API!", booking.Code.Value);
//    }
//}