namespace Notification.Worker.Consumers;

public class BookingCancelledConsumer
    (ISchedulerFactory schedulerFactory,
    EmailService emailService,
    ILogger<BookingCancelledConsumer> logger)
    : IConsumer<BookingCancelledIntegrationEvent>
{
    public async Task Consume(ConsumeContext<BookingCancelledIntegrationEvent> context)
    {
        var msg = context.Message;

        //Xóa ngay lịch nhắc xem phim 2h 
        var scheduler = await schedulerFactory.GetScheduler(context.CancellationToken);
        var deleted = await scheduler.DeleteJob(SendShowtimeReminderJob.CreateJobKey(msg.BookingId), context.CancellationToken);
        if (deleted)
        {
            logger.LogInformation("🗑️ Đã hủy lịch nhắc Quartz của vé {BookingCode}", msg.BookingCode);
        }

        var html = $"""
            <h2>❌ Thông báo hủy vé #{msg.BookingCode}</h2>
            <p>Lý do: <b>{msg.Reason}</b></p>
            <p>Số tiền hoàn lại: <b>{msg.RefundedAmount:N0} {msg.Currency}</b></p>
            <p>Ghế đã hủy: {string.Join(", ", msg.SeatCodes)}</p>
            """;

        await emailService.SendEmailAsync(
            msg.CustomerEmail,
            $"[CinemaHub] Xác nhận hủy vé & hoàn tiền #{msg.BookingCode}",
            html,
            ct: context.CancellationToken);
    }
}