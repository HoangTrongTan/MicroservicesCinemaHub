namespace Seating.API.Features.ReleaseSeats;
public record ReleaseSeatsCommand(Guid ShowtimeId, Guid CustomerId) : ICommand<ReleaseSeatsResult>;
public record ReleaseSeatsResult(bool IsSuccess);
internal class ReleaseSeatsCommandHandler
    (RedisSeatLockService redisSeatLock)
    : ICommandHandler<ReleaseSeatsCommand, ReleaseSeatsResult>
{
    public async Task<ReleaseSeatsResult> Handle(ReleaseSeatsCommand command, CancellationToken cancellationToken)
    {
        await redisSeatLock.ReleaseHoldAsync(command.ShowtimeId, command.CustomerId);

        return new ReleaseSeatsResult(true);
    }
}