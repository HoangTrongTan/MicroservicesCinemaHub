namespace Pricing.Grpc.Consumers;

public class RedeemVoucherConsumer
    (PricingDbContext pricingDbContext,
    ILogger<RedeemVoucherConsumer> logger)
    : IConsumer<RedeemVoucherCommand>
{
    public async Task Consume(ConsumeContext<RedeemVoucherCommand> context)
    {
        var msg = context.Message;
        var code = msg.VoucherCode.Trim().ToUpperInvariant();
        var now = DateTimeOffset.UtcNow;
        var voucher = await pricingDbContext.Vouchers
            .FirstOrDefaultAsync(v => v.Code == code, context.CancellationToken);
        if (voucher is null)
        {
            await context.Publish(new VoucherRedeemFailedEvent(
                msg.BookingId, code, "Voucher không tồn tại"), context.CancellationToken);
            return;
        }

        //Idempotency: Booking này đã Redeem trước đó rồi => báo thành công luôn
        var alreadyRedeemed = await pricingDbContext.VoucherUsages
            .AsNoTracking()
            .AnyAsync(u => u.VoucherId == voucher.Id && u.BookingId == msg.BookingId && !u.IsReleased, context.CancellationToken);

        if (alreadyRedeemed)
        {
            await context.Publish(
                new VoucherRedeemedEvent(msg.BookingId, code), context.CancellationToken);
            return;
        }

        if (!voucher.IsActive || voucher.ExpiresAt <= now || voucher.CurrentUsageCount >= voucher.MaxUsageCount)
        {
            await context.Publish(new VoucherRedeemFailedEvent(
                msg.BookingId, code, "Voucher đã hết hạn hoặc hết lượt sử dụng!!"), context.CancellationToken);
            return;
        }

        await using var tx = await pricingDbContext.Database.BeginTransactionAsync(context.CancellationToken);
        try
        {
            voucher.CurrentUsageCount++;

            // Ghi nhận lịch sử dùng (đụng Unique Index (VucherCode, CustomerId) nếu user dùng 2 lần !!)
            pricingDbContext.VoucherUsages.Add(new VoucherUsage
            {
                Id = Guid.NewGuid(),
                BookingId = msg.BookingId,
                CustomerId = msg.CustomerId,
                VoucherId = voucher.Id,
                RedeemedAt = now,
                IsReleased = false
            });

            await pricingDbContext.SaveChangesAsync(context.CancellationToken);
            await tx.CommitAsync(context.CancellationToken);

            logger.LogInformation(
                "🎟️ Redeem voucher '{Code}' thành công cho Booking {BookingId}",
                code, msg.BookingId);
            await context.Publish(new VoucherRedeemedEvent(msg.BookingId, code), context.CancellationToken);
        }
        // cột xmin ném DbUpdateConcurrencyException,
        // nếu bắt chung với DbUpdateException khi 2 khách cùng 1 mili giây sẽ có 1 khách bị văng faild oan
        //"Mỗi khách hàng chỉ được dùng 1 lần!"
        catch (DbUpdateConcurrencyException)
        {
            // để masstransit retry và db đọc lại xmin mới!!
            await tx.RollbackAsync(context.CancellationToken);
            throw;
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(context.CancellationToken);
            await context.Publish(new VoucherRedeemFailedEvent(msg.BookingId, code, "Mỗi khách hàng chỉ được sử dụng voucher này 1 lần!")
                ,context.CancellationToken);
        }
    }
}

public class ReleaseVoucherConsumer
    (PricingDbContext dbContext,
    ILogger<ReleaseVoucherConsumer> logger)
    : IConsumer<ReleaseVoucherCommand>
{
    public async Task Consume(ConsumeContext<ReleaseVoucherCommand> context)
    {
        var msg = context.Message;
        var code = msg.VoucherCode.Trim().ToUpperInvariant();

        var usage = await dbContext.VoucherUsages
            .Include(u => u.Voucher)
            .FirstOrDefaultAsync(u => u.BookingId == msg.BookingId && u.Voucher.Code == code,
                context.CancellationToken);

        //IDempotency: chưa dùng hoặc đã nhả ghế r, kh trừ currentUsage 2 lần
        if (usage is null || usage.IsReleased)
        {
            logger.LogInformation(
                "🔁 [Saga Compensate] Voucher '{Code}' của Booking {BookingId} chưa dùng hoặc đã nhả trước đó.",
                code, msg.BookingId);
            return;
        }

        usage.IsReleased = true;
        usage.ReleasedAt = DateTimeOffset.UtcNow;
        usage.Voucher.CurrentUsageCount = Math.Max(0, usage.Voucher.CurrentUsageCount - 1);

        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "🔄 [Saga Compensate] Đã hoàn trả voucher '{Code}' cho Booking {BookingId}",
            code, msg.BookingId);
    }
}
