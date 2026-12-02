namespace Seating.API.Features.HoldSeats;
public record HoldSeatsRequest(Guid CustomerId, List<string> SeatCodes);
public record HoldSeatsResponse(Guid ShowtimeId, List<string> SeatCodes, DateTimeOffset ExpiresAt);
public class HoldSeatsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/showtimes/{showtimeId:guid}/seats/hold", async
            (Guid showtimeId, HoldSeatsRequest req, ISender sender) =>
        {
            var result = await sender.Send(new HoldSeatsCommand(showtimeId, req.CustomerId, req.SeatCodes));

            var response = result.Adapt<HoldSeatsResponse>();

            return Results.Ok(response);
        })
        .WithName("HoldSeats")
        .Produces(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status409Conflict)
        .WithTags("Seats")   // 📄 swagger group
        .WithSummary("Hold seats for a showtime"); // 📝 swagger doc
    }
}