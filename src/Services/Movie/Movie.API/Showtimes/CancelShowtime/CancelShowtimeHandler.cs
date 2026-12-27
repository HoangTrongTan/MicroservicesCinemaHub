namespace Movies.API.Showtimes.CancelShowtime;
public record CancelShowtimeCommand(Guid Id, string Reason) : ICommand<CancelShowtimeResult>, ICacheInvalidatorCommand
{
    string[] ICacheInvalidatorCommand.CacheKeys => [$"showtime:{Id}", $"showtime-layout:{Id}"];
}
public record CancelShowtimeResult(bool IsSuccess);
public class CancelShowtimeCommandValidator : AbstractValidator<CancelShowtimeCommand>
{
    public CancelShowtimeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Thiếu Id suất chiếu cần hủy rồi sếp ơi!");
    }
}
internal class CancelShowtimeCommandHandler
    (IPublishEndpoint publishEndpoint,
    IDocumentSession session)
    : ICommandHandler<CancelShowtimeCommand, CancelShowtimeResult>
{
    public async Task<CancelShowtimeResult> Handle(CancelShowtimeCommand command, CancellationToken cancellationToken)
    {
        var showtime = await session.LoadAsync<Showtime>(command.Id, cancellationToken)
            ?? throw new ShowtimeNotFoundException(command.Id);

        if (showtime.Status == ShowtimeStatus.Cancelled)
        {
            throw new BadRequestException("Suất chiếu này đã bị hủy trước đó rồi, hủy gì nữa sếp! 😂");
        }

        if (showtime.StartTime <= DateTime.UtcNow)
        {
            throw new BadRequestException("Phim chiếu rồi (hoặc chiếu xong rồi) thì không thể hủy suất được nha!");
        }

        var movie = await session.LoadAsync<Movie>(showtime.MovieId, cancellationToken);

        showtime.Status = ShowtimeStatus.Cancelled;

        session.Update(showtime);

        await session.SaveChangesAsync(cancellationToken);

        await publishEndpoint.Publish(new ShowtimeCancelledEvent(
            showtime.Id,
            movie?.Title ?? "Unknown Movie",
            showtime.StartTime,
            command.Reason));

        return new CancelShowtimeResult(true);
    }
}