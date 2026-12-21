namespace Seating.API.Features.CheckoutSeats;
public record CheckoutSeatsCommand(
    Guid ShowtimeId,
    Guid CustomerId,
    string? VoucherCode = null,
    SeatingMembershipTier MembershipTier = SeatingMembershipTier.None) : ICommand<CheckoutSeatsResult>;
public record CheckoutSeatsResult(
    Guid BookingId,
    Guid ShowtimeId, 
    List<CheckedOutSeatItem> Seats, 
    decimal TotalAmount,
    decimal DiscountAmount,
    bool IsFallbackPrice);
public class CheckoutSeatsCommandValidator : AbstractValidator<CheckoutSeatsCommand>
{
    public CheckoutSeatsCommandValidator()
    {
        RuleFor(x => x.ShowtimeId).NotEmpty().WithMessage("ShowtimeId không được để trống");
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("CustomerId không được để trống");
        RuleFor(x => x.MembershipTier).IsInEnum().WithMessage("Hạng thành viên không hợp lệ");
    }
}
internal class CheckoutSeatsCommandHandler
    (IMovieApiClient movieApi,
    RedisSeatLockService redisSeatLock,
    IPricingGrpcClient pricingGrpc,
    IPublishEndpoint publish)
    : ICommandHandler<CheckoutSeatsCommand, CheckoutSeatsResult>
{
    public async Task<CheckoutSeatsResult> Handle(CheckoutSeatsCommand cmd, CancellationToken cancellationToken)
    {
        // 1. Verify user vẫn còn quyền giữ ghế trên redis
        var hold = await redisSeatLock.GetUserHoldAsync(cmd.ShowtimeId, cmd.CustomerId);
        if (hold is null || hold.SeatCodes.Count == 0)
            throw new BadRequestException("Hết thời gian giữ ghế hoặc bạn chưa chọn ghế nào! ⏳");

        // 2. Lấy thông tin suất chiếu từ Movie.Api
        var layout = await movieApi.GetShowtimeLayoutAsync(cmd.ShowtimeId, cancellationToken)
            ?? throw new ShowtimeNotFoundException(cmd.ShowtimeId);

        if (layout.IsCancelled || layout.StartTime <= DateTimeOffset.UtcNow)
            throw new BadRequestException("Suất chiếu đã hủy hoặc quá giờ mất rồi!");

        // 3. Tính giá qua Pricing.Grpc (tự fallback nếu sập)
        var pricing = await pricingGrpc.CalculatePriceAsync(
            layout, cmd.CustomerId, hold.SeatCodes, cmd.MembershipTier, cmd.VoucherCode, cancellationToken);

        // 4. Bắn sự kiện sang RabbitMQ cho Booking.Api húp
        var bookingId = Guid.NewGuid();
        var checkoutEvent = new SeatsCheckoutEvent(
            bookingId,
            cmd.ShowtimeId,
            cmd.CustomerId,
            layout.MovieId,
            layout.AuditoriumId,
            layout.StartTime,
            pricing.Seats,
            pricing.TotalAmount,
            pricing.DiscountAmount,
            pricing.AppliedVoucherCode
        );

        await publish.Publish(checkoutEvent, cancellationToken);

        return new CheckoutSeatsResult(
            bookingId, cmd.ShowtimeId, pricing.Seats, pricing.TotalAmount, pricing.DiscountAmount, pricing.IsFallbackPrice);
    }
}