namespace Booking.Domain.Models;

public class Booking : Aggregate<BookingId>
{
    private readonly List<BookingItem> _items = [];

    public BookingCode Code { get; private set; } = default!;
    public CustomerId CustomerId { get; private set; }
    public ShowtimeId ShowtimeId { get; private set; }
    public MovieId MovieId { get; private set; }
    public AuditoriumId AuditoriumId { get; private set; }
    public DateTimeOffset ShowtimeStart { get; private set; }

    public BookingStatus Status { get; private set; }
    public Money TotalAmount { get; private set; } = Money.Zero();
    public Money DiscountAmount { get; private set; } = Money.Zero();
    public Money RefundedAmount { get; private set; } = Money.Zero();
    public string? VoucherCode { get; private set; }
    public string? CancellationReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    public DateTimeOffset? CheckedInAt { get; private set; }
    public DateTimeOffset? RefundedAt { get; private set; }
    public string? FailureReason { get; private set; }

    public IReadOnlyCollection<BookingItem> Items => _items.AsReadOnly();
    private Booking() { }

    public static Booking Create(
        CustomerId customerId,
        ShowtimeId showtimeId,
        MovieId movieId,
        AuditoriumId auditoriumId,
        DateTimeOffset showtimeStart,
        IEnumerable<(string SeatCode, string SeatType, Money OriginalPrice, Money FinalPrice)> seatItems,
        Money totalAmount,
        Money discountAmount,
        string? voucherCode,
        DateTimeOffset now,
        TimeSpan? paymentWindow = null,
        BookingId? bookingId = null)
    {
        var itemList = seatItems.ToList();
        if (itemList.Count == 0)
            throw new DomainException("Đơn đặt vé phải có ít nhất 1 ghế!");

        var id = bookingId ?? BookingId.New();
        var booking = new Booking
        {
            Id = id,
            Code = BookingCode.Generate(),
            CustomerId = customerId,
            ShowtimeId = showtimeId,
            MovieId = movieId,
            AuditoriumId = auditoriumId,
            ShowtimeStart = showtimeStart,
            Status = BookingStatus.Pending,
            TotalAmount = totalAmount,
            DiscountAmount = discountAmount,
            RefundedAmount = Money.Zero(totalAmount.Currency),
            VoucherCode = string.IsNullOrWhiteSpace(voucherCode) ? null : voucherCode.Trim().ToUpperInvariant(),
            CreatedAt = now,
            ExpiresAt = now.Add(paymentWindow ?? TimeSpan.FromMinutes(10))
        };

        foreach (var item in itemList)
        {
            booking._items.Add(new BookingItem(
                id, item.SeatCode, item.SeatType, item.OriginalPrice, item.FinalPrice));
        }

        booking.AddDomainEvent(new BookingCreatedEvent(
            booking.Id, booking.CustomerId, booking.ShowtimeId, booking.TotalAmount, booking.GetSeatCodes()));

        return booking;
    }
    public void Confirm(DateTimeOffset confirmedAt)
    {
        if (Status is not (BookingStatus.Pending or BookingStatus.AwaitingPayment))
            throw new DomainException("$Không thể xác nhận đơn vé đang ở trạng thái {Status}!");

        if (confirmedAt > ExpiresAt)
            throw new DomainException("Đơn đặt vé đã hết hạn thanh toán!");

        Status = BookingStatus.Confirmed;
        ConfirmedAt = confirmedAt;

        AddDomainEvent(new BookingConfirmedEvent(
            Id, Code.Value, CustomerId, ShowtimeId, ShowtimeStart, TotalAmount, GetSeatCodes()));
    }
    public void Cancel(string reason, 
        DateTimeOffset cancelledAt, 
        RefundPolicyService refundPolicyService,
        bool forceByShowtimeCancelled = false)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Phải cung cấp lý do hủy vé!");

        if (Status != BookingStatus.Confirmed)
            throw new DomainException($"Chỉ đơn Confirm mới đc hủy (hiện tại: {Status})");

        if (!forceByShowtimeCancelled && (ShowtimeStart - cancelledAt).TotalHours < 2)
            throw new DomainException("Không thể hủy vé trong vòng 2 tiếng trước giờ chiếu!");

        // Nếu đơn chưa thanh toán (Pending) thì hoàn 0đ; nếu đã thanh toán (Confimed) thì tính theo chính sách
        RefundedAmount = forceByShowtimeCancelled
            ? TotalAmount
            : refundPolicyService.CalculateRefund(TotalAmount, ShowtimeStart, cancelledAt);
        Status = BookingStatus.Cancelled;
        CancellationReason = reason.Trim();
        CancelledAt = cancelledAt;

        AddDomainEvent(new BookingCancelledEvent(
            Id, Code.Value, CustomerId, ShowtimeId, GetSeatCodes(), RefundedAmount, CancellationReason));
    }

    public void MarkAsAwaitingPayment()
    {
        if (Status != BookingStatus.Pending)
            throw new DomainException($"Chỉ đơn Pending mới chuyển sang AwaitingPayment (hiện tại: {Status})!");
        Status = BookingStatus.AwaitingPayment;
    }

    public void CheckIn(DateTimeOffset checkedInAt)
    {
        if (Status != BookingStatus.Confirmed)
            throw new DomainException($"Chỉ vé đã Confirmed mới được Check-in (hiện tại: {Status})!");

        Status = BookingStatus.CheckedIn;
        CheckedInAt = checkedInAt;
    }

    public void MarkAsFailed(string reason)
    {
        if (Status is not (BookingStatus.Pending or BookingStatus.AwaitingPayment))
            throw new DomainException($"Không thể đánh dấu Failed cho đơn hàng ở trạng thái {Status}");

        Status = BookingStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Saga failed" : reason.Trim();
    }
    public void MarkAsRefunded(DateTimeOffset refundedAt)
    {
        if (Status != BookingStatus.Cancelled)
            throw new DomainException($"Chỉ đơn Cancelled mới có thể đánh dấu là Refunded (hiện tại: {Status})");

        Status = BookingStatus.Refunded;
        RefundedAt = refundedAt;
    }
    private IReadOnlyList<string> GetSeatCodes() => _items.Select(b => b.SeatCode).ToList();
}