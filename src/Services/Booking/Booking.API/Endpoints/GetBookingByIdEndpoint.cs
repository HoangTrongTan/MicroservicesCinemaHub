namespace Booking.API.Endpoints;

public class GetBookingByIdEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/bookings/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetBookingByIdQuery(id));

            return Results.Ok(result);
        })
        .WithName("GetBookingById")
        .Produces<BookingDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithTags("Bookings")
        .WithSummary("Get booking details by ID");
    }
}