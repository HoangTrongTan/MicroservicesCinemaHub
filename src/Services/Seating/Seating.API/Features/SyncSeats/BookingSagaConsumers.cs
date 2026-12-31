namespace Seating.API.Features.SyncSeats;

public class BookingConfirmedConsumer
    (IDocumentSession document,
    ILogger<BookingConfirmedConsumer> logger,
    RedisSeatLockService seatLockService,
    IHubContext<SeatMapHub, ISeatMapClient> hubContext)
    : IConsumer<BookingConfirmedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<BookingConfirmedIntegrationEvent> context)
    {
        var msg = context.Message;

        var showtimeSeats = await document.LoadAsync<ShowtimeBookedSeats>(msg.ShowtimeId, context.CancellationToken)
            ?? new ShowtimeBookedSeats { Id = msg.ShowtimeId };

        var now = DateTimeOffset.UtcNow;
        foreach (var seatcode in msg.SeatCodes)
        {
            var code = seatcode.ToUpperInvariant();
            showtimeSeats.BookedSeats[code] = new BookedSeatDetail(
                code, msg.BookingId, msg.CustomerId, now);
        }

        document.Store(showtimeSeats);
        await document.SaveChangesAsync(context.CancellationToken);

        await seatLockService.ReleaseHoldAsync(msg.ShowtimeId, msg.CustomerId);

        await hubContext.Clients.Group(SeatMapHub.GroupName(msg.ShowtimeId))
            .SeatStatusChanged(
                new SeatStatusChangedMessage(
                    msg.ShowtimeId,
                    msg.SeatCodes,
                    SeatStatus.Booked,
                    now));

        logger.LogInformation(
            "🍿 [Saga Confirmed] Đã chốt cứng ghế [{Seats}] suất {ShowtimeId} (Booking={BookingId})!",
            string.Join(", ", msg.SeatCodes), msg.ShowtimeId, msg.BookingId);

    }
}

public class BookingCancelledConsumer
    (RedisSeatLockService redisSeatLock,
    IDocumentSession documetSession,
    ILogger<BookingCancelledConsumer> logger,
    IHubContext<SeatMapHub, ISeatMapClient> hubContext)
    : IConsumer<BookingCancelledIntegrationEvent>
{
    public async Task Consume(ConsumeContext<BookingCancelledIntegrationEvent> context)
    {
        var msg = context.Message;
        var now = DateTimeOffset.UtcNow;
        var showtimeSeats = await documetSession.LoadAsync<ShowtimeBookedSeats>(msg.ShowtimeId,
            context.CancellationToken);
        var removed = false;
        if(showtimeSeats is not null)
        {
            foreach (var seatCode in msg.SeatCodes)
            {
                var code = seatCode.ToUpperInvariant();
                if(showtimeSeats.BookedSeats.TryGetValue(code, out var detail)
                    && detail.BookingId == msg.BookingId)
                {
                    showtimeSeats.BookedSeats.Remove(code);
                    removed = true;
                }

            }
            if (removed)
            {
                documetSession.Store(showtimeSeats);
                await documetSession.SaveChangesAsync(context.CancellationToken);
            }
        }

        var released = await redisSeatLock.ReleaseHoldAsync(msg.ShowtimeId, msg.CustomerId);

        if (removed || released)
        {
            await hubContext.Clients.Group(SeatMapHub.GroupName(msg.ShowtimeId))
                .SeatStatusChanged(new SeatStatusChangedMessage(
                    msg.ShowtimeId,
                    msg.SeatCodes,
                    SeatStatus.Available,
                    now));
        }

        logger.LogInformation(
            "🔓 [Saga Cancelled] Đã nhả ghế [{Seats}] suất {ShowtimeId} (Lý do: {Reason})",
            string.Join(", ", msg.SeatCodes), msg.ShowtimeId, msg.Reason);
    }
}

public class ReleaseSeatsConsumer
    (RedisSeatLockService RedisSeatLock,
    ILogger<ReleaseSeatsConsumer> logger,
    IHubContext<SeatMapHub, ISeatMapClient> hubContext)
    : IConsumer<ReleaseSeatsCommand>
{
    public async Task Consume(ConsumeContext<ReleaseSeatsCommand> context)
    {
        var msg = context.Message;
        var now = DateTimeOffset.UtcNow;
        var released = await RedisSeatLock.ReleaseHoldAsync(msg.ShowtimeId, msg.CustomerId);

        if (released)
        {
            await hubContext.Clients.Group(SeatMapHub.GroupName(msg.ShowtimeId))
                .SeatStatusChanged(new SeatStatusChangedMessage(
                    msg.ShowtimeId,
                    msg.SeatCodes,
                    SeatStatus.Available,
                    now));
        }

        logger.LogInformation(
            "⏰ [Saga Expired] Đã nhả lock ghế [{Seats}] suất {ShowtimeId} (Booking={BookingId})",
            string.Join(", ", msg.SeatCodes), msg.ShowtimeId, msg.BookingId);
    }
}
