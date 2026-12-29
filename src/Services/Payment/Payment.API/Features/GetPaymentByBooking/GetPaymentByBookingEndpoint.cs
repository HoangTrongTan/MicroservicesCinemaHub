namespace Payment.API.Features.GetPaymentByBooking;

public class GetPaymentByBookingEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/payments/booking/{bookingId:guid}", async (Guid BookingId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetPaymentByBookingQuery(BookingId));

            return Results.Ok(result);
        })
        .WithName("GetPaymentByBooking")
        .RequireAuthorization()
        .Produces<List<PaymentDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithTags("Payments")
        .WithDescription("Get payment history for a booking");
    }
}