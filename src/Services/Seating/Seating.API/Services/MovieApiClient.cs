namespace Seating.API.Services;
public interface IMovieApiClient
{
    Task<ShowtimeLayoutDto?> GetShowtimeLayoutAsync(Guid showtimeId, CancellationToken cancellation = default);
}
public class MovieApiClient 
    (HttpClient httpClient, ILogger<MovieApiClient> logger)
    : IMovieApiClient
{
    public Task<ShowtimeLayoutDto?> GetShowtimeLayoutAsync(Guid showtimeId, CancellationToken cancellation = default)
    {
        
    }
}