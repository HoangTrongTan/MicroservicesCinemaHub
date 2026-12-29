using BuildingBlocks.Security;

namespace Booking.API.Endpoints;
public record CancelBookingRequest(string Reason);
public class CancelBookingEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings/{id:guid}/cancel", async (
            Guid id,
            CancelBookingRequest request,
            ISender sender,
            ICurrentUser currentUser,
            CancellationToken ct) =>
        {
            var results = await sender.Send(new CancelBookingCommand(id, currentUser.UserId, request.Reason), ct);

            return Results.Ok(results);
        })
        .WithName("CancelBooking")
        .RequireAuthorization(AuthExtensions.Policies.CustomerOnly)
        .Produces<CancelBookingResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .WithTags("Bookings")
        .WithSummary("Cancel a booking and calculate refund");
    }
}