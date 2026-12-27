namespace Seating.API.Features.CheckoutSeats;
public record CheckoutSeatsRequest
    (string? VoucherCode = null, SeatingMembershipTier MembershipTier = SeatingMembershipTier.None);
public record CheckoutSeatsResponse(
    Guid BookingId,
    Guid ShowtimeId,
    List<CheckedOutSeatItem> Seats,
    decimal TotalAmount,
    decimal DiscountAmount,
    bool IsFallbackPrice);
public class CheckoutSeatsEndpoint 
    (ICurrentUser currentUser)
    : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/showtimes/{showtimeId:guid}/seats/checkout", async (Guid showtimeId, CheckoutSeatsRequest request, ISender sender) =>
        {
            var result = await sender.Send(new CheckoutSeatsCommand(
                showtimeId, currentUser.UserId, request.VoucherCode, request.MembershipTier));

            return Results.Accepted(value: result.Adapt<CheckoutSeatsResponse>());
        })
        .WithName("CheckoutSeats")
        .RequireAuthorization(AuthExtensions.Policies.CustomerOnly)
        .Produces<CheckoutSeatsResponse>(StatusCodes.Status202Accepted)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithTags("Seats")
        .WithSummary("Checkout held seats and publish event to RabbitMQ");
    }
}