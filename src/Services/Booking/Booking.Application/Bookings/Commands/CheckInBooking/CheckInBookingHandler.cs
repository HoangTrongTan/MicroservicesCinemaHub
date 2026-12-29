namespace Booking.Application.Bookings.Commands.CheckInBooking;
public record CheckInBookingCommand(Guid BookingId) : ICommand<CheckInBookingResult>;
public record CheckInBookingResult(
    Guid BookingId,
    string BookingCode,
    string Status,
    DateTimeOffset CheckedInAt);
public class CheckInBookingCommandValidator : AbstractValidator<CheckInBookingCommand>
{
    public CheckInBookingCommandValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty().WithMessage("Mã đặt vé không được để trống!");
    }
}
internal class CheckInBookingCommandHandler
    (IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : ICommandHandler<CheckInBookingCommand, CheckInBookingResult>
{
    public async Task<CheckInBookingResult> Handle(CheckInBookingCommand cmd, CancellationToken ct)
    {
        var bookingId = BookingId.Of(cmd.BookingId);

        var booking = await dbContext.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
            ?? throw new BookingNotFoundException(cmd.BookingId);

        booking.CheckIn(timeProvider.GetUtcNow());

        await dbContext.SaveChangesAsync(ct);

        return new CheckInBookingResult(
            booking.Id.Value,
            booking.Code.Value,
            booking.Status.ToString(),
            booking.CheckedInAt!.Value);
    }
}