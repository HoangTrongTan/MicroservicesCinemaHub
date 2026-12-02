namespace Seating.API.Features.ReleaseSeats;

public class ReleaseSeatsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/showtimes/{showtimeId:guid}/seats/hold", async (Guid showtimeId, [FromQuery] Guid customerId, ISender sender) =>
        {
            await sender.Send(new ReleaseSeatsCommand(showtimeId, customerId));

            return Results.NoContent();
        })
        .WithName("ReleaseSeats")
        .Produces(StatusCodes.Status204NoContent)
        .WithTags("Seats")
        .WithSummary("Release held seats for a customer");
    }
}