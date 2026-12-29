namespace Seating.API.Features.ReleaseSeats;

public class ReleaseSeatsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/showtimes/{showtimeId:guid}/seats/hold", async 
            (Guid showtimeId, ICurrentUser currentUser, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new ReleaseSeatsCommand(showtimeId, currentUser.UserId), ct);

            return Results.NoContent();
        })
        .WithName("ReleaseSeats")
        .RequireAuthorization(AuthExtensions.Policies.CustomerOnly)
        .Produces(StatusCodes.Status204NoContent)
        .WithTags("Seats")
        .WithSummary("Release held seats for a customer");
    }
}