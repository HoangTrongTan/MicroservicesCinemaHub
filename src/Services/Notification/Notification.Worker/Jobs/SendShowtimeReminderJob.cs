namespace Notification.Worker.Jobs;

public class SendShowtimeReminderJob
    (EmailService emailService,
    ILogger<SendShowtimeReminderJob> logger)
    : IJob
{
    public const string GroupName = "showtime-reminders";
    public static JobKey CreateJobKey(Guid bookingId) => new($"reminder-{bookingId}", GroupName);
    public async Task Execute(IJobExecutionContext context)
    {
        var data = context.MergedJobDataMap;
        var bookingCode = data.GetString("BookingCode")!;
        var customerEmail = data.GetString("CustomerEmail")!;
        var seats = data.GetString("Seats")!;
        var showtimeText = data.GetString("ShowtimeText")!;

        var html = $"""
            <h2>⏰ Sắp tới giờ xem phim rồi sếp ơi!</h2>
            <p>Suất chiếu của vé <b>{bookingCode}</b> sẽ bắt đầu lúc <b>{showtimeText}</b> (còn 2 tiếng nữa).</p>
            <p>Ghế của bạn: <b>{seats}</b>. Nhớ mang theo mã QR trong email xác nhận trước đó nhé!</p>
            """;

        await emailService.SendEmailAsync(
            customerEmail,
            $"[CinemaHub] Nhắc lịch xem phim - Mã vé {bookingCode}",
            html,
            ct: context.CancellationToken);

        logger.LogInformation("⏰ [Quartz] Đã gửi mail nhắc lịch 2h cho vé {BookingCode}!", bookingCode);
    }
}