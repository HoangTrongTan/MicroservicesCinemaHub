namespace Booking.Infrastructure.BackgroundJobs;

public class BookingExpirationWorker
    (IServiceScopeFactory scopeFactory,
    ILogger<BookingExpirationWorker> logger,
    TimeProvider timeProvider)
    : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // PeriodicTimer implement IDisposable, using var đảm bảo timer đc giải phóng khi worker dừng.
        using var timer = new PeriodicTimer(PollingInterval);

        logger.LogInformation(
            "⏰ BookingExpirationWorker đã khởi động (quét mỗi {Seconds}s)...",
            PollingInterval.TotalSeconds);

        // WaitForNextTickAsync trả về false khi bị cancel hoặc timer bị Dispose.
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ExpireStaleBookingsAsync(stoppingToken);
            // Ngoại lệ được ném ra trong một luồng khi thao tác mà luồng đó đang thực thi bị hủy bỏ.
            // stoppingToken.IsCancellationRequested kiểm tra xem có yêu cầu hủy hay chưa.
            } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            } catch (Exception ex)
            {
                logger.LogError(ex,
                    "🔥 Lỗi không mong muốn khi quét đơn đặt vé hết hạn!");
            }
        }
    }
    private async Task ExpireStaleBookingsAsync(CancellationToken ct)
    {
        // BackgroundService là singleton -> Bắt buộc tạo Scope mới mỗi lần quét để lấy DbContext (Scopped)!
        // CreateAsyncScope trả về AsyncServiceScope implements IAsyncDisposable
        await using var scope = scopeFactory.CreateAsyncScope();

        //GetRequiredService lấy bất kỳ service nào đã đăng ký trong container
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = timeProvider.GetUtcNow();

        // Xử lý theo lô (Batch 50) chống tràn RAM khi có đợt vé bom tấn hết hạn đồng loạt
        var expiredBookings = await dbContext.Bookings
            .Include(b => b.Items)
            .Where(b => b.Status == BookingStatus.Pending && b.ExpiresAt <= now)
            .OrderBy(b => b.ExpiresAt)
            .Take(50)
            .ToListAsync(ct);

        if (expiredBookings.Count == 0) return;

        foreach(var booking in expiredBookings)
        {
            try
            {
                //booking.MarkAsExpired(now);
                await dbContext.SaveChangesAsync(ct);

                logger.LogInformation(
                    "⌛ Đơn {BookingCode} quá hạn -> Chuyển Expired & đẩy Outbox nhả ghế!",
                    booking.Code.Value);
            } catch (DbUpdateConcurrencyException)
            {
                // Khách vừa kịp thanh toán hoặc tự hủy đúng mili giây này -> xmin bảo vệ thành công!
                logger.LogWarning(
                    "⚔️ Concurrency conflict khi expire đơn {BookingCode} -> Bỏ qua an toàn!",
                    booking.Code.Value);

                //DbContext có một ChangeTracker:
                //danh sách các entity nó đang theo dõi, kèm trạng thái (Unchanged, Modified, Added, Deleted, Detached)
                //Gán State = Detached nghĩa là "gỡ booking này ra khỏi ChangeTracker"
                dbContext.Entry(booking).State = EntityState.Detached;
            }
        }
    }
}