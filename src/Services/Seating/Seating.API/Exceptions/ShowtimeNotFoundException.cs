namespace Seating.API.Exceptions;

public class ShowtimeNotFoundException(Guid showtimeId) : NotFoundException("Showtime", showtimeId);