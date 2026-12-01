namespace Seating.API.Features.GetSeatMap;
public record GetSeatMapResponse(
    Guid ShowtimeId, DateTimeOffset StartTime, decimal BasePrice, List<SeatStateDto> Seats);
public class GetSeatMapEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/showtimes/{showtimeId:guid}/seats", async (Guid showtimeId, ISender sender) =>
        {
            var result = await sender.Send(new GetSeatMapQuery(showtimeId));

            var response = result.Adapt<GetSeatMapResult>();

            return Results.Ok(response);
        })
        .WithName("GetSeatMap")
        .Produces<GetSeatMapResult>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);
    }
}