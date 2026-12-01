namespace Seating.API.Services;
public interface IMovieApiClient
{
    Task<ShowtimeLayoutDto?> GetShowtimeLayoutAsync(Guid showtimeId, CancellationToken cancellation = default);
}
public class MovieApiClient 
    (HttpClient httpClient, ILogger<MovieApiClient> logger)
    : IMovieApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    public async Task<ShowtimeLayoutDto?> GetShowtimeLayoutAsync(Guid showtimeId, CancellationToken cancellation = default)
    {
        var response = await httpClient.GetAsync($"/showtimes/{showtimeId}/layout", cancellation);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            logger.LogWarning("Không tìm thấy suất chiếu {ShowtimeId} bên Movies.API 👀", showtimeId);
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ShowtimeLayoutDto>(JsonOptions);
    }
}