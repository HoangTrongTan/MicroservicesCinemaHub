namespace Movies.API.Showtimes.CancelShowtime;
public record CancelShowtimeRequest(string? Reason);
public record CancelShowtimeResponse(bool IsSuccess);
public class CancelShowtimeEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/showtimes/{id:guid}/cancel", async (Guid id, CancelShowtimeRequest? request, ISender sender) =>
        {
            var reason = string.IsNullOrWhiteSpace(request?.Reason)
                ? "Rạp hủy suất chiếu vì lý do kỹ thuật"
                : request.Reason.Trim();
            var result = await sender.Send(new CancelShowtimeCommand(id, reason));
            var response = result.Adapt<CancelShowtimeResponse>();

            return Results.Ok(response);
        })
        .WithName("CancelShowtime")
        .RequireAuthorization(AuthExtensions.Policies.AdminOnly)
        .Produces<CancelShowtimeResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithSummary("Cancel Showtime")
        .WithDescription("Hủy suất chiếu (chuyển trạng thái sang Cancelled và xóa cache Redis)");
    }
}