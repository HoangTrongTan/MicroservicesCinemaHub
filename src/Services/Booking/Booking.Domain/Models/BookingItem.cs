namespace Booking.Domain.Models;

public class BookingItem : Entity<BookingItemId>
{
    public BookingId BookingId { get; private set; }
    public string SeatCode { get; private set; } = string.Empty;
    public string SeatType { get; private set; } = string.Empty;
    public Money OriginalPrice { get; private set; } = Money.Zero();
    public Money FinalPrice { get; private set; } = Money.Zero();
    private BookingItem() { }
    internal BookingItem(BookingId bookingId, string seatCode, string seatType, Money originalPrice, Money finalPrice)
        : base(BookingItemId.New())
    {
        if (string.IsNullOrWhiteSpace(seatCode))
            throw new DomainException("Mã ghế không được rỗng!");

        BookingId = bookingId;
        seatCode = SeatCode;
        SeatType = seatType;
        OriginalPrice = originalPrice;
        FinalPrice = finalPrice;
    }
}