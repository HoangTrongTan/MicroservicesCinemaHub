namespace Movies.API.Movies.DeleteMovie;
public record DeleteMovieResponse(bool IsSuccess);
public class DeleteMovieEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/movies/{id}", async(Guid id, ISender sender) =>
        {
            var result = await sender.Send(new DeleteMovieCommand(id));

            var response = result.Adapt<DeleteMovieResponse>();

            return Results.Ok(response);
        })
        .WithName("DeleteMovie")
        .RequireAuthorization(AuthExtensions.Policies.AdminOnly)
        .Produces<DeleteMovieResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .WithSummary("Delete Movie")
        .WithDescription("Delete Movie");
    }
}