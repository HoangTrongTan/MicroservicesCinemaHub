namespace Booking.Application.Bookings.Saga;

// SagaStateMachineInstance là class cơ sở của MassTransit
// dùng để lưu trạng thái của một saga (một quy trình nhiều bước, kéo dài, có thể kéo theo nhiều message)
// Saga là gì, vd: Một quy trình như "đặt vé" gồm nhiều bước 
// => Saga cần nhớ mình đang ở bước nào giữa các lần nhận message. Phần "nhớ" đó chính là state instance.
public class BookingSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; } // chính là bookingId
    public string CurrentState { get; set; } = string.Empty;

    public Guid ShowtimeId { get; set; }
    public Guid CustomerId { get; set; }
    public List<string> SeatCodes { get; set; } = [];
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "VND";

    public string? VoucherCode { get; set; }
    public bool VoucherRedeemed { get; set; } // Cờ nhớ để biết có cần ReleaseVoucher khi Compensate không

    public Guid? PaymentTimeoutTokenId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? FailureReason { get; set; }

    // Optimistic Concurrency của Postgress (xmin) chống 2 event đạp cùng 1 lúc vào Saga row.
    public uint RowVersion { get; set; }
}