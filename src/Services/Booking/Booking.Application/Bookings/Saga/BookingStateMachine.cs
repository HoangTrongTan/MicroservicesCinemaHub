namespace Booking.Application.Bookings.Saga;

//Đây là class cơ sở để mô tả quy trình bằng code
//Có những trạng thái nào
//Từ trạng thái này, nhận message nào thì chuyển sang trạng thái nào
//Khi chuyển, làm gì (gửi message, cập nhật dữ liệu, hủy...)
public class BookingStateMachine : MassTransitStateMachine<BookingSagaState>
{
    // State Là kiểu của MassTransit, đại diện cho một trạng thái. Nó chỉ là "nhãn" (có tên), không chứa dữ liệu nghiệp vụ.
    public State RedeemingVoucher { get; private set; } = null!;
    public State AwaitingPayment { get; private set; } = null!;
    public State Completed { get; private set; } = null!;
    public State Failed { get; private set; } = null!;

    //Event là thứ kích hoạt chuyển bước. Nó là câu nói ở thì Qúa Khứ
    public Event<SeatsCheckoutEvent> SeatsCheckout { get; private set; } = null!;
    public Event<VoucherRedeemedEvent> VoucherRedeemed { get; private set; } = null!;
    public Event<VoucherRedeemFailedEvent> VoucherRedeemFailed { get; private set; } = null!;
    public Event<PaymentSucceededEvent> PaymentSucceeded { get; private set; } = null!;
    public Event<PaymentFailedEvent> PaymentFailed { get; private set; } = null!;

    // tham số 1 Saga nào sở hữu lịch hẹn này, tham số 2 Message sẽ được gửi về khi hẹn đến giờ
    public Schedule<BookingSagaState, BookingPaymentTimeout> PaymentTimeout { get; private set; } = null!;

    public BookingStateMachine(ILogger<BookingStateMachine> logger)
    {
        // Báo Saga dùng cột CurrentState của BookingSagaState lưu trạng thái hiện tại
        InstanceState(x => x.CurrentState);

        // Đây là event đến và khai báo cách mastransit lấy CorrelationId để tìm khóa saga instance tương ứng
        Event(() => SeatsCheckout, x => x.CorrelateById(ctx => ctx.Message.BookingId));
        Event(() => VoucherRedeemed, x => x.CorrelateById(ctx => ctx.Message.BookingId));
        Event(() => VoucherRedeemFailed, x => x.CorrelateById(ctx => ctx.Message.BookingId));
        Event(() => PaymentSucceeded, x => x.CorrelateById(ctx => ctx.Message.BookingId));
        Event(() => PaymentFailed, x => x.CorrelateById(ctx => ctx.Message.BookingId));

        // Hẹn giờ 5 phút timeout thanh toán đúng chuẩn Spec
        // MassTransit cần lưu một token (mã định danh của lịch hẹn) để sau này có thể hủy đúng lịch bằng Unschedule
        Schedule(() => PaymentTimeout, instance => instance.PaymentTimeoutTokenId, s =>
        {
            s.Delay = TimeSpan.FromMinutes(5);
            s.Received = r => r.CorrelateById(ctx => ctx.Message.BookingId); // dòng này trả về BookingPaymentTimeout
            // rồi Masstransit search CorrelateById để tìm saga -> liên quan tới hàm When(event)
        });

        // tùy khai báo event nào làm khởi đầu
        Initially(
            When(SeatsCheckout)
            .Then(ctx =>
            {
                var m = ctx.Message;
                ctx.Saga.ShowtimeId = m.ShowtimeId;
                ctx.Saga.CustomerId = m.CustomerId;
                ctx.Saga.SeatCodes = m.Seats.Select(s => s.SeatCode).ToList();
                ctx.Saga.TotalAmount = m.TotalAmount;
                ctx.Saga.Currency = "VND";
                ctx.Saga.VoucherCode = m.VoucherCode;
                ctx.Saga.CreatedAt = DateTimeOffset.UtcNow;

                logger.LogInformation(
                    "🎬 [Saga START] BookingId={BookingId}, Voucher={Voucher}",
                    ctx.Saga.CorrelationId, m.VoucherCode ?? "None");
            })
            .IfElse(
                ctx => !string.IsNullOrWhiteSpace(ctx.Saga.VoucherCode),
                thenBinder => thenBinder
                    .Publish(ctx => new RedeemVoucherCommand(
                            ctx.Saga.CorrelationId, ctx.Saga.CustomerId, ctx.Saga.VoucherCode))
                    .TransitionTo(RedeemingVoucher),
                elseBinder => elseBinder
                    .Publish(ctx => new MarkBookingAwaitingPaymentCommand(ctx.Saga.CorrelationId))
                    .Publish(ctx => new ProcessPaymentCommand(
                        ctx.Saga.CorrelationId,
                        ctx.Saga.CustomerId,
                        ctx.Saga.TotalAmount,
                        ctx.Saga.Currency,
                        IdempotencyKey: $"saga-pay-{ctx.Saga.CorrelationId}"))
                    .Schedule(PaymentTimeout, ctx => new BookingPaymentTimeout(ctx.Saga.CorrelationId)) // Đặt giờ
                    .TransitionTo(AwaitingPayment)
            )
        );

        // Đang giữ voucher
        During(RedeemingVoucher, // Chạy khi CurrentSatte là RedeemingVoucher 
            When(VoucherRedeemed)
                .Then(ctx =>
                {
                    ctx.Saga.VoucherRedeemed = true;
                    logger.LogInformation(
                        "🎟️ [Saga] Voucher '{Code}' redeemed -> Bắn ProcessPayment!", ctx.Message.VoucherCode);
                })
                .Publish(ctx => new MarkBookingAwaitingPaymentCommand(ctx.Saga.CorrelationId))
                .Publish(ctx => new ProcessPaymentCommand(
                    ctx.Saga.CorrelationId,
                    ctx.Saga.CustomerId,
                    ctx.Saga.TotalAmount,
                    ctx.Saga.Currency,
                    IdempotencyKey: $"saga-pay-{ctx.Saga.CorrelationId}"))
                .Schedule(PaymentTimeout, ctx => new BookingPaymentTimeout(ctx.Saga.CorrelationId))
                .TransitionTo(AwaitingPayment),

            When(VoucherRedeemFailed)
                .Then(ctx =>
                {
                    ctx.Saga.FailureReason = $"Voucher lỗi: {ctx.Saga.FailureReason}";
                    logger.LogWarning(
                        "🚨 [Saga COMPENSATE] Voucher xịt ({Reason}) -> Nhả ghế & Fail Booking!", ctx.Message.Reason);
                })
                .Publish(ctx => new ReleaseSeatsCommand(
                    ctx.Saga.CorrelationId, ctx.Saga.ShowtimeId, ctx.Saga.CustomerId, ctx.Saga.SeatCodes, ctx.Saga.FailureReason!))
                .Publish(ctx => new FailBookingCommand(
                    ctx.Saga.CorrelationId, ctx.Saga.FailureReason!))
                .TransitionTo(Failed)
        );


    }
}