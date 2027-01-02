namespace Notification.Worker.Consumers;

public class ShowtimeCancelledConsumer
    (ILogger<ShowtimeCancelledConsumer> logger)
    : IConsumer<ShowtimeCancelledEvent>
{
    public Task Consume(ConsumeContext<ShowtimeCancelledEvent> context)
    {
        var msg = context.Message;
        // Các email chi tiết từng khách(kèm số tiền hoàn 100 %) đã được bắn qua BookingCancelledIntegrationEvent!
        // Consumer này đóng vai trò ghi log audit / báo cáo sự cố cho đội vận hành rạp (tránh spam 2 email cho khách!)
        logger.LogWarning(
            "📢 [Ops Alert] Suất chiếu {ShowtimeId} ({MovieTitle} - {Start:u}) đã bị hủy. Lý do: {Reason}",
            msg.ShowtimeId, msg.MovieTitle, msg.ShowtimeStart, msg.Reason);

        return Task.CompletedTask;
    }
}