namespace Booking.Application.Bookings.Commands.CreateBooking;
public record CreateBookingCommand (
    Guid BookingId,
    Guid ShowtimeId,
    Guid CustomerId,
    Guid MovieId,
    Guid AuditoriumId,
    DateTimeOffset ShowtimeStart,
    List<CheckedOutSeatItem> Seats,
    decimal TotalAmount,
    decimal DiscountAmount,
    string? VoucherCode) : ICommand<CreateBookingResult>;
public record CreateBookingResult(Guid BookingId, string BookingCode, bool IsDuplicate);
public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.ShowtimeId)
            .NotEmpty().WithMessage("Mã suất chiếu không được để trống!");

        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Mã khách hàng không được để trống!");

        RuleFor(x => x.MovieId)
            .NotEmpty().WithMessage("Mã phim không được để trống!");

        RuleFor(x => x.AuditoriumId)
            .NotEmpty().WithMessage("Mã phòng chiếu không được để trống!");

        RuleFor(x => x.Seats)
            .NotEmpty().WithMessage("Đơn đặt vé phải có ít nhất 1 ghế!");

        RuleFor(x => x.TotalAmount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Tổng tiền không được âm (hiện tại: {PropertyValue})!");
    }
}
internal class CreateBookingCommandHandler
    (IApplicationDbContext dbContext,
    TimeProvider timeProvider,
    ILogger<CreateBookingCommandHandler> logger)
    : ICommandHandler<CreateBookingCommand, CreateBookingResult>
{
    public async Task<CreateBookingResult> Handle(CreateBookingCommand cmd, CancellationToken ct)
    {
        var showtimeId = ShowtimeId.Of(cmd.ShowtimeId);
        var customerId = CustomerId.Of(cmd.CustomerId);
        var bookingId = BookingId.Of(cmd.BookingId);

        // Lớp 1: (App-level Idempotency): Đã có đơn pending cho xuất này rồi -> trả về luôn, không đẻ đơn rác!
        var existing = await dbContext.Bookings
            .AsNoTracking()
            .FirstOrDefaultAsync(b =>
                b.ShowtimeId == showtimeId &&
                b.CustomerId == customerId &&
                b.Status == BookingStatus.Pending, ct);

        if (existing is not null)
        {
            logger.LogInformation(
                "Phát hiện event trùng lặp (Idempotent): trả lại đơn Pending {BookingCode} cho khách {CustomerId}",
                existing.Code.Value, cmd.CustomerId);

            return new CreateBookingResult(existing.Id.Value, existing.Code.Value, IsDuplicate: true);
        }

        var seatItems = cmd.Seats.Select(s => (
            s.SeatCode,
            s.SeatType,
            Money.Vnd(s.OriginalPrice),
            Money.Vnd(s.FinalPrice)));

        var booking = BookingEntity.Create(
            bookingId: bookingId,
            customerId: customerId,
            showtimeId: showtimeId,
            movieId: MovieId.Of(cmd.MovieId),
            auditoriumId: AuditoriumId.Of(cmd.AuditoriumId),
            showtimeStart: cmd.ShowtimeStart,
            seatItems: seatItems,
            totalAmount: Money.Vnd(cmd.TotalAmount),
            discountAmount: Money.Vnd(cmd.DiscountAmount),
            voucherCode: cmd.VoucherCode,
            now: timeProvider.GetUtcNow());

        dbContext.Bookings.Add(booking);

        try
        {
            await dbContext.SaveChangesAsync(ct);
            return new CreateBookingResult(booking.Id.Value, booking.Code.Value, IsDuplicate: false);
        } catch (DbUpdateException ex)
        {
            // Lớp 2 (race condition): 2 message rơi xuống cùng 1 mili giây -> Partial Unique Index Postgres chặn lại
            var winner = await dbContext.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.ShowtimeId == showtimeId &&
                    b.CustomerId == customerId &&
                    b.Status == BookingStatus.Pending, ct);

            if (winner is not null)
            {
                logger.LogWarning(ex,
                    "Race condition bị Partial Unique Index chặn thành công! Trả lại đơn {BookingCode}",
                    winner.Code.Value);

                return new CreateBookingResult(winner.Id.Value, winner.Code.Value, IsDuplicate: true);
            }

            throw;
        }
    }
}