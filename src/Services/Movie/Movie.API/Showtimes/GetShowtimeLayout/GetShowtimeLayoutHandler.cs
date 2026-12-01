namespace Movies.API.Showtimes.GetShowtimeLayout;
public record GetShowtimeLayoutQuery(Guid ShowtimeId) : IQuery<GetShowtimeLayoutResult>, ICacheableQuery
{
    string ICacheableQuery.CacheKey => $"showtime-layout:{ShowtimeId}";
    TimeSpan? ICacheableQuery.Expiration => TimeSpan.FromMinutes(5);
}

public record GetShowtimeLayoutResult(
    Guid ShowtimeId,
    Guid MovieId,
    Guid CinemaId,
    Guid AuditoriumId,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    decimal BasePrice,
    ShowtimeStatus Status,
    List<SeatLayoutItemDto> Seats
);
public record SeatLayoutItemDto(
    string SeatCode,
    string Row,
    int Column,
    SeatType Type,
    string? PairSeatCode
);
internal class GetShowtimeLayoutHandler
    (IDocumentSession session)
    : IQueryHandler<GetShowtimeLayoutQuery, GetShowtimeLayoutResult>
{
    public async Task<GetShowtimeLayoutResult> Handle(GetShowtimeLayoutQuery query, CancellationToken cancellationToken)
    {
        var showtime = await session.LoadAsync<Showtime>(query.ShowtimeId, cancellationToken)
            ?? throw new ShowtimeNotFoundException(query.ShowtimeId);

        var auditorium = await session.LoadAsync<Auditorium>(showtime.AuditoriumId, cancellationToken)
            ?? throw new AuditoriumNotFoundException(showtime.AuditoriumId);

        var seats = auditorium.SeatLayout
            .Select(s => new SeatLayoutItemDto(
                    SeatCode: $"{s.Row}{s.Column}",
                    Row: s.Row,
                    Column: s.Column,
                    Type: s.Type,
                    PairSeatCode: s.PairSeatCode
             ))
            .ToList();

        return new GetShowtimeLayoutResult(
                ShowtimeId: showtime.Id,
                MovieId: showtime.MovieId,
                CinemaId: showtime.CinemaId,
                AuditoriumId: showtime.AuditoriumId,
                showtime.StartTime,
                showtime.EndTime,
                showtime.BasePrice,
                showtime.Status,
                seats
            );
    }
}