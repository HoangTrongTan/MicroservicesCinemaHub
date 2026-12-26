namespace Booking.Application.Bookings.EventHandlers.Integration;

public class SeatsCheckoutEventHandler
    (ISender sender, ILogger<SeatsCheckoutEventHandler> logger)
    : IConsumer<SeatsCheckoutEvent>
{
    public async Task Consume(ConsumeContext<SeatsCheckoutEvent> context)
    {
        var msg = context.Message;

        logger.LogInformation(
            "🐇 Đã húp SeatsCheckoutEvent! Showtime={ShowtimeId}, Customer={CustomerId}, Seats={SeatCount}",
            msg.ShowtimeId, msg.CustomerId, msg.Seats);

        var command = new CreateBookingCommand(
            BookingId: msg.BookingId,
            ShowtimeId: msg.ShowtimeId,
            CustomerId: msg.CustomerId,
            MovieId: msg.MovieId,
            AuditoriumId: msg.AuditoriumId,
            ShowtimeStart: msg.StartTime,
            Seats: msg.Seats,
            TotalAmount: msg.TotalAmount,
            DiscountAmount: msg.DiscountAmount,
            VoucherCode: msg.VoucherCode);

        var results = await sender.Send(command);

        logger.LogInformation(
            "✅ Xử lý xong Booking {BookingCode} (Id={BookingId}, Duplicate={IsDuplicate})",
            results.BookingCode, results.BookingId, results.IsDuplicate);
    }
}