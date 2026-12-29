namespace Booking.API.Endpoints;

public class GetBookingsByCustomerEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/bookings/my", async (ISender sender, ICurrentUser currentUser, CancellationToken ct) =>
        {
            var results = await sender.Send(new GetBookingsByCustomerQuery(currentUser.UserId), ct);

            return Results.Ok(results);
        })
        .WithName("GetBookingsByCustomer")
        .RequireAuthorization(AuthExtensions.Policies.CustomerOnly)
        .Produces<List<BookingDto>>(StatusCodes.Status200OK)
        .WithTags("Bookings")
        .WithSummary("Get all bookings for a customer");
    }
}