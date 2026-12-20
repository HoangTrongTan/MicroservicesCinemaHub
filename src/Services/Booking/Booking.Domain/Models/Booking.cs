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
        TimeSpan? paymentWindow = null)
    {
        var itemList = seatItems.ToList();
        if (itemList.Count == 0)
            throw new DomainException("Đơn đặt vé phải có ít nhất 1 ghế!");

        var bookingId = BookingId.New();
        var booking = new Booking
        {
            Id = bookingId,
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
                bookingId, item.SeatCode, item.SeatType, item.OriginalPrice, item.FinalPrice));
        }

        booking.AddDomainEvent(new BookingCreatedEvent(
            booking.Id, booking.CustomerId, booking.ShowtimeId, booking.TotalAmount, booking.GetSeatCodes()));

        return booking;
    }
    public void Confirm(DateTimeOffset confirmedAt)
    {
        if (Status != BookingStatus.Pending)
            throw new DomainException("$\"Không thể xác nhận đơn vé đang ở trạng thái {Status}!\"");

        if (confirmedAt > ExpiresAt)
            throw new DomainException("Đơn đặt vé đã hết hạn thanh toán!");

        Status = BookingStatus.Confirmed;
        ConfirmedAt = confirmedAt;

        AddDomainEvent(new BookingConfirmedEvent(
            Id, CustomerId, ShowtimeId, GetSeatCodes()));
    }
    public void Cancel(string reason, DateTimeOffset cancelledAt, RefundPolicyService refundPolicyService)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Phải cung cấp lý do hủy vé!");

        if (Status is BookingStatus.Cancelled or BookingStatus.Expired)
            throw new DomainException($"Đơn vé đã ở trạng thái {Status}, không thể hủy tiếp!");

        if (Status == BookingStatus.Confirmed && (ShowtimeStart - cancelledAt).TotalHours < 2)
            throw new DomainException("Không thể hủy vé trong vòng 2 tiếng trước giờ chiếu!");

        // Nếu đơn chưa thanh toán (Pending) thì hoàn 0đ; nếu đã thanh toán (Confimed) thì tính theo chính sách
        RefundedAmount = Status == BookingStatus.Confirmed
            ? refundPolicyService.CalculateRefund(TotalAmount, ShowtimeStart, cancelledAt)
            : Money.Zero(TotalAmount.Currency);
        Status = BookingStatus.Cancelled;
        CancellationReason = reason.Trim();
        CancelledAt = cancelledAt;

        AddDomainEvent(new BookingCancelledEvent(Id, CustomerId, ShowtimeId, GetSeatCodes(), RefundedAmount, CancellationReason));
    }
    public void MarkAsExpired(DateTimeOffset now)
    {
        if (Status != BookingStatus.Pending)
            throw new DomainException($"Chỉ đơn Pending mới có thể chuyển sang Expired (hiện tại: {Status})!");
        if (now < ExpiresAt)
            throw new DomainException("Chưa tới thời điểm hết hạn thanh toán!");

        Status = BookingStatus.Expired;
        AddDomainEvent(new BookingExpiredEvent(Id, ShowtimeId, CustomerId, GetSeatCodes()));
    }
    private IReadOnlyList<string> GetSeatCodes() => _items.Select(b => b.SeatCode).ToList();
}