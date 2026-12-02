namespace Seating.API.Features.HoldSeats;
public record HoldSeatsCommand(Guid ShowtimeId, Guid CustomerId, List<string> SeatCodes) : ICommand<HoldSeatsResult>;
public enum HoldErrorType { None, NotFound, BadRequest, Conflict }
public record HoldSeatsResult(Guid ShowtimeId, List<string> SeatCodes, DateTimeOffset ExpiresAt);
internal class HoldSeatsHandler
    (IMovieApiClient movieApiClient,
    RedisSeatLockService seatLockService,
    IQuerySession session)
    : ICommandHandler<HoldSeatsCommand, HoldSeatsResult>
{
    public async Task<HoldSeatsResult> Handle(HoldSeatsCommand command, CancellationToken cancellationToken)
    {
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

        foreach (var (seatCode, customerId) in heldSeats)
        {
            if (customerId != command.CustomerId) // Loại trừ ghế của chính mình còn đổi ghế được 
                occupied.Add(seatCode);
        }

        // Check luật ghế couple + cấm ghế F.A
        var validation = SeatValidationRules.Validate(layout.Seats, occupied, command.SeatCodes);
        if (!validation.IsValid)
            throw new BadRequestException(validation.ErrorMessage!);

        // Chốt đơn bằng automic(100%)
        var holdResult = await seatLockService.HoldSeatsAsync(command.ShowtimeId, command.CustomerId, command.SeatCodes);
        if (!holdResult.Success)
            throw new ConflictException($"Ghế {holdResult.ConflictingSeatCode} vừa bị người khác nhanh tay hốt mất rồi! 😭");

        return new HoldSeatsResult(command.ShowtimeId, command.SeatCodes, holdResult.ExpiresAt!.Value);
    }
}