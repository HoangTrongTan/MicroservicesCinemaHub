namespace Seating.API.Features.GetSeatMap;
public record GetSeatMapQuery(Guid ShowtimeId) : IQuery<GetSeatMapResult>;
public record SeatStateDto(
    string SeatCode, string Row, int Column, SeatType Type,
    string? PairSeatCode, SeatStatus Status, Guid? HeldByCustomerId = null);
public record GetSeatMapResult(
    Guid ShowtimeId, DateTimeOffset StartTime, decimal BasePrice, List<SeatStateDto> Seats);

internal class GetSeatMapQueryHandler
    (IMovieApiClient movieApiClient,
    RedisSeatLockService redisSeatLock,
    IQuerySession session)
    : IQueryHandler<GetSeatMapQuery, GetSeatMapResult>
{
    public async Task<GetSeatMapResult> Handle(GetSeatMapQuery query, CancellationToken cancellationToken)
    {
        var layout = await movieApiClient.GetShowtimeLayoutAsync(query.ShowtimeId, cancellationToken);
        if (layout is null) throw new ShowtimeNotFoundException(query.ShowtimeId);

        // Chạy song song Redis + Marten cho lẹ
        var heldTask = redisSeatLock.GetHeldSeatsAsync(query.ShowtimeId);
        var bookedTask = session.LoadAsync<ShowtimeBookedSeats>(query.ShowtimeId, cancellationToken);
        await Task.WhenAll(heldTask, bookedTask);

        var heldSeats = heldTask.Result;
        var bookedSeats = bookedTask.Result?.BookedSeats ?? [];

        var seats = layout.Seats.Select(s =>
        {
            if (bookedSeats.ContainsKey(s.SeatCode))
                return new SeatStateDto(s.SeatCode, s.Row, s.Column, s.Type, s.PairSeatCode, SeatStatus.Booked);
            if (heldSeats.TryGetValue(s.SeatCode, out var holderId))
            {
                return new SeatStateDto(s.SeatCode, s.Row, s.Column, s.Type, s.PairSeatCode, SeatStatus.Held, holderId);
            }

            return new SeatStateDto(s.SeatCode, s.Row, s.Column, s.Type, s.PairSeatCode, SeatStatus.Available);
        }).ToList();

        return new GetSeatMapResult(query.ShowtimeId, layout.StartTime, layout.BasePrice, seats);
    }
}