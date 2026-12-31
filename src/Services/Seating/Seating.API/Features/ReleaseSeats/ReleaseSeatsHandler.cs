namespace Seating.API.Features.ReleaseSeats;
public record ReleaseSeatsCommand(Guid ShowtimeId, Guid CustomerId) : ICommand<ReleaseSeatsResult>;
public record ReleaseSeatsResult(bool IsSuccess);
internal class ReleaseSeatsCommandHandler
    (RedisSeatLockService redisSeatLock,
    IHubContext<SeatMapHub, ISeatMapClient> hubContext)
    : ICommandHandler<ReleaseSeatsCommand, ReleaseSeatsResult>
{
    public async Task<ReleaseSeatsResult> Handle(ReleaseSeatsCommand cmd, CancellationToken cancellationToken)
    {
        var currentHold = await redisSeatLock.GetUserHoldAsync(cmd.ShowtimeId, cmd.CustomerId);
        var released = await redisSeatLock.ReleaseHoldAsync(cmd.ShowtimeId, cmd.CustomerId);
        var now = DateTimeOffset.UtcNow;
        if (released && currentHold is { SeatCodes.Count: > 0 })
        {
            await hubContext.Clients.Group(SeatMapHub.GroupName(cmd.ShowtimeId))
                .SeatStatusChanged(new SeatStatusChangedMessage(
                    cmd.ShowtimeId,
                    currentHold.SeatCodes,
                    SeatStatus.Available,
                    now));
        }

        return new ReleaseSeatsResult(true);
    }
}