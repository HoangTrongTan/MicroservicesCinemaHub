namespace Booking.Application.Bookings.Commands.CancelBooking;
public record CancelBookingCommand(Guid BookingId, Guid CustomerId, string Reason)
    : ICommand<CancelBookingResult>;
public record CancelBookingResult(Guid BookingId, string Status, decimal RefundedAmount, string Currency);
public class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(x => x.BookingId)
            .NotEmpty().WithMessage("Mã đặt vé không được để trống!");

        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Mã khách hàng không được để trống!");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Lý do hủy vé không được để trống!")
            .MaximumLength(500).WithMessage("Lý do hủy vé không được vượt quá 500 ký tự!");
    }
}
internal class CancelBookingCommandHandler
    (IApplicationDbContext dbContext,
    RefundPolicyService refundPolicy,
    TimeProvider timeProvider)
    : ICommandHandler<CancelBookingCommand, CancelBookingResult>
{
    public async Task<CancelBookingResult> Handle(CancelBookingCommand cmd, CancellationToken ct)
    {
        // Phải Include(b => b.Items) vì Domain Event BookingCancelEvent cần danh sách để nhả ghế
        var booking = await dbContext.Bookings
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == BookingId.Of(cmd.BookingId) &&
                                      b.CustomerId == CustomerId.Of(cmd.CustomerId), ct)
            ?? throw new BookingNotFoundException(cmd.BookingId);

        booking.Cancel(cmd.Reason, timeProvider.GetUtcNow(), refundPolicy);

        await dbContext.SaveChangesAsync(ct);

        return new CancelBookingResult(
            booking.Id.Value, 
            booking.Status.ToString(),
            booking.RefundedAmount.Amount, 
            booking.RefundedAmount.Currency);
    }
}