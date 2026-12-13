namespace Payment.API.Models;
public enum PaymentStatus
{
    Succeeded = 0,
    Failed = 1,
    Refunded = 2
}
public class PaymentTransaction
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid CustomerId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public decimal RefundedAmount { get; set; }

    public PaymentStatus Status { get; set; }
    public string? ExternalTransactionId { get; set; }
    public string? FailureReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }
}