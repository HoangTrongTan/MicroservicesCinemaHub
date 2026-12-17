namespace Payment.API.Features.GetPaymentByBooking;

public record PaymentDto(
    Guid Id,
    Guid BookingId,
    Guid CustomerId,
    decimal Amount,
    decimal RefundedAmount,
    string Currency,
    string Status,
    string? ExternalTransactionId,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RefundedAt);
public record GetPaymentByBookingQuery(Guid BookingId) : IQuery<List<PaymentDto>>;
internal class GetPaymentByBookingQueryHandler
    (PaymentDbContext dbContext)
    : IQueryHandler<GetPaymentByBookingQuery, List<PaymentDto>>
{
    public async Task<List<PaymentDto>> Handle(GetPaymentByBookingQuery qr, CancellationToken ct)
    {
        var payments = await dbContext.Payments
            .AsNoTracking()
            .Where(p => p.BookingId == qr.BookingId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PaymentDto(
                p.Id, p.BookingId, p.CustomerId, p.Amount, p.RefundedAmount, p.Currency, p.Status.ToString(),
                p.ExternalTransactionId, p.FailureReason, p.CreatedAt, p.RefundedAt))
            .ToListAsync(ct);

        if (payments.Count == 0)
            throw new NotFoundException("Payment for Booking", qr.BookingId);

        return payments;
    }
}