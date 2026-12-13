namespace Payment.API.Features.ProcessPayment;
public record ProcessPaymentCommand(
    string IdempotencyKey,
    Guid BookingId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    bool SimulateFailure,
    string? FailureReason) : ICommand<ProcessPaymentResult>;
public record ProcessPaymentResult(
    Guid PaymentId,
    Guid BookingId,
    string Status,
    string? ExternalTransactionId,
    string? FailureReason,
    bool IsDuplicate);
public class ProcessPaymentCommandValidator : AbstractValidator<ProcessPaymentCommand>
{
    public ProcessPaymentCommandValidator()
    {
        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("Bắt buộc phải truyền Header 'Idempotency-Key'!")
            .MaximumLength(100).WithMessage("Idempotency-Key không được vượt quá 100 ký tự!");
        
        RuleFor(x => x.BookingId)
            .NotEmpty().WithMessage("Mã đặt vé không được để trống!");

        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Mã khách hàng không được để trống!");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Số tiền thanh toán phải lớn hơn 0!");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Đơn vị tiền tệ không được để trống!")
            .Length(3).WithMessage("Đơn vị tiền tệ phải có đúng 3 ký tự (ví dụ: VND, USD)!");
    }
}
internal class ProcessPaymentCommandHandler
    (PaymentDbContext dbContext,
    IPublishEndpoint publishEndpoint,
    TimeProvider timeProvider,
    ILogger<ProcessPaymentCommandHandler> logger)
    : ICommandHandler<ProcessPaymentCommand, ProcessPaymentResult>
{
    public async Task<ProcessPaymentResult> Handle(ProcessPaymentCommand cmd, CancellationToken ct)
    {
        var key = cmd.IdempotencyKey.Trim();
        var currency = cmd.Currency.Trim().ToUpperInvariant();

        // Lớp 1 (Fast-path Idempotency): Đã từng xử lý key này -> trả về y nguyên kq cũ không trừ tiền lần nữa
        var existingByKey = await dbContext.Payments
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);

        if (existingByKey is not null)
        {
            logger.LogInformation("🔁 Trùng Idempotency-Key '{Key}' -> Trả lại giao dịch {PaymentId}", key, existingByKey.Id);
            return MapToResult(existingByKey, true);
        }

        // Chặn đơn hàng đã thanh toán thành công trước đó rồi
        var alreadyPaid = await dbContext.Payments
            .AsNoTracking()
            .AnyAsync(p => p.BookingId == cmd.BookingId && p.Status == PaymentStatus.Succeeded, ct);

        if (alreadyPaid)
            throw new BadHttpRequestException($"Đơn đặt vé {cmd.BookingId} đã được thanh toán thành công trước đó!");

        var now = timeProvider.GetUtcNow();
        var payment = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            BookingId = cmd.BookingId,
            CustomerId = cmd.CustomerId,
            IdempotencyKey = key,
            Amount = cmd.Amount,
            Currency = cmd.Currency,
            RefundedAmount = 0m,
            CreatedAt = now
        };

        // Gỉa lập cổng thanh toán (VNPay/Stripe) để test cả 2 nhánh Saga (Pass & Fail)
        if (cmd.SimulateFailure)
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = string.IsNullOrWhiteSpace(cmd.FailureReason)
                ? "Số dư tài khoản không đủ (Simulated)"
                : cmd.FailureReason.Trim();

            // Quan trọng: gọi publish trước savechangeAsync để ghi chung vào bảng OutboxMessage
            await publishEndpoint.Publish(new PaymentFailedEvent(
                payment.Id, payment.BookingId, payment.CustomerId, payment.FailureReason, now), ct);
        } else
        {
            payment.Status = PaymentStatus.Succeeded;
            payment.ExternalTransactionId = $"PAY-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

            await publishEndpoint.Publish(new PaymentSucceededEvent(
                payment.Id, payment.BookingId, payment.CustomerId, payment.Amount, payment.Currency, now), ct);
        }

        dbContext.Payments.Add(payment);

        try
        {
            // AUTOMIC COMMIT: Lưu PaymentTransaction + Outbox Message trong đúng 1 transaction Postgres
            await dbContext.SaveChangesAsync();

            logger.LogInformation(
                "💳 Thanh toán {Status} cho Booking {BookingId} (PaymentId={PaymentId}) -> Đã đẩy Event vào Outbox!",
                payment.Status, payment.BookingId, payment.Id);

            return MapToResult(payment, isDuplicate: false);
        } catch (DbUpdateException ex)
        {
            // Lớp 2 (Race condition): 2 requesttrùng Idempotency-Key đạp vào cùng 1 mili s
            var winner = await dbContext.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdempotencyKey == key, ct);
            if (winner is not null)
            {
                logger.LogInformation(ex,
                    "⚔️ Chặn đứng Race Condition trùng Idempotency-Key '{Key}'!", key);
                return MapToResult(winner, isDuplicate: true);
            }

            //Nếu không trùng key mà vẫn văng DbUpdateException -> đụng vào Partial Unique Index của BookingId
            var paidWinner = await dbContext.Payments
                .AsNoTracking()
                .AnyAsync(p => p.BookingId == cmd.BookingId && p.Status == PaymentStatus.Succeeded, ct);

            if (paidWinner)
                throw new BadHttpRequestException($"Đơn đặt vé {cmd.BookingId} vừa được thanh toán bởi một giao dịch khác!");

            throw;
        }
    }
    private static ProcessPaymentResult MapToResult(PaymentTransaction payment, bool isDuplicate) => new(
        payment.Id,
        payment.BookingId,
        payment.Status.ToString(),
        payment.ExternalTransactionId,
        payment.FailureReason,
        isDuplicate);
}