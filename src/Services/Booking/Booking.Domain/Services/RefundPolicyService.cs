namespace Booking.Domain.Services;

public class RefundPolicyService
{
    public Money CalculateRefund(Money paidAmount, DateTimeOffset showtimeStart, DateTimeOffset cancelledAt)
    {
        var hoursBeforeShowtime = (showtimeStart - cancelledAt).TotalHours;

        var refundRate = hoursBeforeShowtime switch
        {
            >= 24 => 1.0m, // Hủy trước >= 24 tiếng: hoàn 100%
            >= 2 => 0.5m, // Hủy trước 2 - 24 tiếng: hoàn 50%
            _ => 0.0m // Sát giờ chiếu < 2 tiếng, không hoàn
        };

        return Money.Of(Math.Round(paidAmount.Amount * refundRate, 0), paidAmount.Currency);
    }
}