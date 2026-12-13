namespace Booking.API.Endpoints;

public class GetBookingsByCustomerEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/bookings/customer/{customerId:guid}", async (Guid customerId, ISender sender, CancellationToken ct) =>
        {
            var results = await sender.Send(new GetBookingsByCustomerQuery(customerId));

            return Results.Ok(results);
        })
        .WithName("GetBookingsByCustomer")
        .Produces<List<BookingDto>>(StatusCodes.Status200OK)
        .WithTags("Bookings")
        .WithSummary("Get all bookings for a customer");
    }
}