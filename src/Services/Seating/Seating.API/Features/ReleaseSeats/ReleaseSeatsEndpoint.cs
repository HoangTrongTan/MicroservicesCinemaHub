namespace Seating.API.Features.ReleaseSeats;

public class ReleaseSeatsEndpoint 
    (ICurrentUser currentUser)
    : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/showtimes/{showtimeId:guid}/seats/hold", async (Guid showtimeId, ISender sender) =>
        {
            await sender.Send(new ReleaseSeatsCommand(showtimeId, currentUser.UserId));

            return Results.NoContent();
        })
        .WithName("ReleaseSeats")
        .RequireAuthorization(AuthExtensions.Policies.CustomerOnly)
        .Produces(StatusCodes.Status204NoContent)
        .WithTags("Seats")
        .WithSummary("Release held seats for a customer");
    }
}