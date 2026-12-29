namespace Booking.API.Endpoints;

public class GetBookingByIdEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/bookings/{id:guid}", async (Guid id, ISender sender, ICurrentUser currentUser, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetBookingByIdQuery(id), ct);

            if (result.CustomerId != currentUser.UserId && 
                !currentUser.IsInRole("Admin") &&
                !currentUser.IsInRole("Staff"))
            {
                return Results.Forbid();
            }

            return Results.Ok(result);
        })
        .WithName("GetBookingById")
        .RequireAuthorization()
        .Produces<BookingDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithTags("Bookings")
        .WithSummary("Get booking details by ID");
    }
}