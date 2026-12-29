namespace Booking.API.Endpoints;

public class CheckInBookingEndpoint
    : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings/{id:guid}/check-in", async(
            Guid id,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new CheckInBookingCommand(id), ct);
            return Results.Ok(result);
        })
        .WithName("CheckInBooking")
        .RequireAuthorization(AuthExtensions.Policies.StaffOnly)
        .Produces<CheckInBookingResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .WithTags("Bookings")
        .WithSummary("Staff scans QR to check in a confirmed booking");
    }
}