namespace Movies.API.Showtimes.GetShowtimeLayout;
public record GetShowtimeLayoutResponse(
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
public class GetShowtimeLayoutEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/showtimes/{id:guid}/layout", async(Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetShowtimeLayoutQuery(id));

            var response = result.Adapt<GetShowtimeLayoutResponse>();

            return Results.Ok(response);
        })
        .WithName("GetShowtimeLayout")
        .Produces<GetShowtimeLayoutResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithSummary("Lấy thông tin suất chiếu kèm sơ đồ ghế (cho Seating.API)");
    }
}