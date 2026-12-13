namespace Booking.API.Endpoints;
public record CancelBookingRequest(Guid CustomerId, string Reason);
public class CancelBookingEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/bookings/{id:guid}/cancel", async (
            Guid id,
            CancelBookingRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            var results = await sender.Send(new CancelBookingCommand(id, request.CustomerId, request.Reason));

            return Results.Ok(results);
        })
        .WithName("CancelBooking")
        .Produces<CancelBookingResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .WithTags("Bookings")
        .WithSummary("Cancel a booking and calculate refund");
    }
}