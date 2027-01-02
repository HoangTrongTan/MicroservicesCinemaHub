namespace Notification.Worker.Consumers;

public class BookingConfirmedConsumer
    (TicketPdfGenerator pdfGenerator,
    EmailService emailService,
    TimeProvider timeProvider,
    ISchedulerFactory schedulerFactory,
    ILogger<BookingConfirmedConsumer> logger)
    : IConsumer<BookingConfirmedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<BookingConfirmedIntegrationEvent> context)
    {
        var msg = context.Message;

        //1. Render vé điện tử PDF kèm mã
        var pdfBytes = pdfGenerator.GenerateTicketPdf(new TicketPdfModel(
            msg.BookingCode, msg.CustomerEmail, msg.ShowtimeStart, msg.SeatCodes, msg.TotalAmount, msg.Currency));

        //Vì server lưu và truyền thời gian theo UTC, còn khách ở Việt Nam đọc theo giờ địa phương (UTC+7).
        //Nếu hiển thị thẳng UTC, giờ chiếu sẽ lệch 7 tiếng.
        var showtimeLocal = msg.ShowtimeStart.ToOffset(TimeSpan.FromHours(7)).ToString("HH:mm dd/MM/yyyy");
        var html = $"""
            <h2>🎉 Đặt vé CinemaHub thành công!</h2>
            <p>Mã vé: <b>{msg.BookingCode}</b></p>
            <p>Ghế: <b>{string.Join(", ", msg.SeatCodes)}</b></p>
            <p>Giờ chiếu: <b>{showtimeLocal}</b></p>
            <p>Vé điện tử (PDF kèm mã QR) được đính kèm ngay bên dưới.</p>
            """;
        await emailService.SendEmailAsync(
            msg.CustomerEmail,
            $"[CinemaHub] Vé điện tử #{msg.BookingCode}",
            html,
            ($"CinemaHub-Ticket-{msg.BookingCode}.pdf", pdfBytes, "application/pdf"),
            context.CancellationToken);

        //2.Đặt lịch Quatz gửi mail nhắc trước 2 tiếng (chỉ đặt nếu còn > 2 tiếng nữa mới chiếu)
        var remindAt = msg.ShowtimeStart.AddHours(-2);
        if (remindAt > timeProvider.GetUtcNow())
        {
            //lấy scheduler Quartz.
            var scheduler = await schedulerFactory.GetScheduler(context.CancellationToken);
            var jobKey = SendShowtimeReminderJob.CreateJobKey(msg.BookingId);

            var job = JobBuilder.Create<SendShowtimeReminderJob>()
                    .WithIdentity(jobKey)
                    .UsingJobData("BookingCode", msg.BookingCode)
                    .UsingJobData("CustomerEmail", msg.CustomerEmail)
                    .UsingJobData("Seats", string.Join(", ", msg.SeatCodes))
                    .UsingJobData("ShowtimeText", showtimeLocal)
                    .Build();

            var trigger = TriggerBuilder.Create()
                    .WithIdentity($"trigger-{msg.BookingId}", SendShowtimeReminderJob.GroupName)
                    .StartAt(remindAt)
                    .Build();

            // replace: true -> Chống lỗi trùng JobKey nếu RabbitMQ gửi lặp message (Idempotency)!
            await scheduler.ScheduleJob(job, new HashSet<ITrigger> { trigger }, replace: true, context.CancellationToken);

            logger.LogInformation("📅 Đã hẹn lịch Quartz nhắc vé {BookingCode} vào lúc {RemindAt:u}", msg.BookingCode, remindAt);
        }
    }
}