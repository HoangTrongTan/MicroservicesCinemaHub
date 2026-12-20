namespace Booking.Domain.Enums;

public enum BookingStatus
{
    Pending = 0,
    AwaitingPayment = 1,
    Confirmed = 2,
    CheckedIn = 3,
    Failed = 4,
    Cancelled = 5,
    Refunded = 6
}