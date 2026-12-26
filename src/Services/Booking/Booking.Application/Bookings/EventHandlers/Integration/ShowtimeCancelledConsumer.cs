namespace Booking.Application.Bookings.EventHandlers.Integration;

public class ShowtimeCancelledConsumer
    (IApplicationDbContext db,
    RefundPolicyService refundPolicy,
    TimeProvider timeProvider,
    ILogger<ShowtimeCancelledConsumer> logger)
    : IConsumer<ShowtimeCancelledEvent>
{
    public async Task Consume(ConsumeContext<ShowtimeCancelledEvent> ctx)
    {
        var msg = ctx.Message;
        var showtimeId = ShowtimeId.Of(msg.ShowtimeId);
        var now = timeProvider.GetUtcNow();

        var affectedBookings = await db.Bookings
            .Include(b => b.Items)
            .Where(b => b.ShowtimeId == showtimeId && b.Status == BookingStatus.Confirmed)
            .ToListAsync(ctx.CancellationToken);

        if (affectedBookings.Count == 0) return;
        // hoàn tiền cả phòng
        foreach (var booking in affectedBookings)
        {
            // Hoàn hết kể cả sát giờ
            // DomainEvent đẩy IntergrationEvent
            booking.Cancel($"Rạp hủy suất chiếu: {msg.Reason}", now, refundPolicy, forceByShowtimeCancelled: true);
        }

        await db.SaveChangesAsync(ctx.CancellationToken);

        logger.LogWarning(
            "💸 [ShowtimeCancelled] Đã hủy & kích hoạt hoàn tiền 100% cho {Count} đơn thuộc suất {ShowtimeId}!",
            affectedBookings.Count, msg.ShowtimeId);
    }
}