namespace Seating.API.Features.HoldSeats;
public record HoldSeatsCommand(Guid ShowtimeId, Guid CustomerId, List<string> SeatCodes) : ICommand<HoldSeatsResult>;
public enum HoldErrorType { None, NotFound, BadRequest, Conflict }
public record HoldSeatsResult(Guid ShowtimeId, List<string> SeatCodes, DateTimeOffset ExpiresAt);
internal class HoldSeatsHandler
    (IMovieApiClient movieApiClient,
    RedisSeatLockService seatLockService,
    IQuerySession session,
    IHubContext<SeatMapHub, ISeatMapClient> hubContext)
    : ICommandHandler<HoldSeatsCommand, HoldSeatsResult>
{
    public async Task<HoldSeatsResult> Handle(HoldSeatsCommand command, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var normalizedSeats = command.SeatCodes
            .Select(s => s.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        var layout = await movieApiClient.GetShowtimeLayoutAsync(command.ShowtimeId, cancellationToken)
            ?? throw new NotFoundException("Suất chiếu không tồn tại!");

        if (layout.IsCancelled || layout.StartTime <= DateTimeOffset.UtcNow)
            throw new BadRequestException("Suất chiếu đã hủy hoặc quá giờ rồi sếp ơi!");

        // Lấy ghế đã có chủ + booked bởi người khác
        var heldSeats = await seatLockService.GetHeldSeatsAsync(command.ShowtimeId);
        var bookedDoc = await session.LoadAsync<ShowtimeBookedSeats>(command.ShowtimeId, cancellationToken);

        var occupied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (bookedDoc is not null)
            occupied.UnionWith(bookedDoc.BookedSeats.Keys);

        var previousMySeats = new List<string>();
        foreach (var (seatCode, customerId) in heldSeats)
        {
            if (customerId != command.CustomerId) // Loại trừ ghế của chính mình còn đổi ghế được 
                occupied.Add(seatCode);
            else
                previousMySeats.Add(seatCode.ToUpperInvariant());
        }

        // Check luật ghế couple + cấm ghế F.A
        var validation = SeatValidationRules.Validate(layout.Seats, occupied, normalizedSeats);
        if (!validation.IsValid)
            throw new BadRequestException(validation.ErrorMessage!);

        // Chốt đơn bằng automic(100%)
        var holdResult = await seatLockService.HoldSeatsAsync(command.ShowtimeId, command.CustomerId, normalizedSeats);
        if (!holdResult.Success)
            throw new ConflictException($"Ghế {holdResult.ConflictingSeatCode} vừa bị người khác nhanh tay hốt mất rồi! 😭");

        var releasedOldSeats = previousMySeats
            .Except(normalizedSeats, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var group = hubContext.Clients.Group(SeatMapHub.GroupName(command.ShowtimeId));

        if (releasedOldSeats.Count > 0)
        {
            await group.SeatStatusChanged(new SeatStatusChangedMessage(
                command.ShowtimeId,
                releasedOldSeats,
                SeatStatus.Available,
                now));
        }

        await group.SeatStatusChanged(
                new SeatStatusChangedMessage(
                    command.ShowtimeId,
                    normalizedSeats, 
                    SeatStatus.Held, now));

        return new HoldSeatsResult(command.ShowtimeId, normalizedSeats, holdResult.ExpiresAt!.Value);
    }
}