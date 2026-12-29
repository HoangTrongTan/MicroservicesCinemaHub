namespace Payment.API.Features.ProcessPayment;
public record ProcessPaymentRequest(
    Guid BookingId,
    decimal Amount,
    string Currency = "VND",
    bool SimulateFailure = false,
    string? FailureReason = null);
public class ProcessPaymentEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/payments", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ProcessPaymentRequest request,
            ISender sender,
            ICurrentUser currentUser,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new ProcessPaymentCommand(
                idempotencyKey,
                request.BookingId,
                currentUser.UserId,
                request.Amount,
                request.Currency,
                request.SimulateFailure,
                request.FailureReason), ct);

            return Results.Ok(result);
        })
        .WithName("ProcessPayment")
        .RequireAuthorization()
        .Produces<ProcessPaymentResult>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithTags("Payments")
        .WithSummary("Process a payment with Idempotency-Key and Outbox");
    }
}