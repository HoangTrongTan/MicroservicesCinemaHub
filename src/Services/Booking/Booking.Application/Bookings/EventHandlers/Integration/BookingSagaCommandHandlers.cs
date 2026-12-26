namespace Booking.Application.Bookings.EventHandlers.Integration;

public class MarkBookingAwaitingPaymentConsumer
    (IApplicationDbContext db)
    : IConsumer<MarkBookingAwaitingPaymentCommand>
{
    public async Task Consume(ConsumeContext<MarkBookingAwaitingPaymentCommand> context)
    {
        var msg = context.Message;
        var bookingId = BookingId.Of(msg.BookingId);
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, context.CancellationToken)
            ?? throw new InvalidOperationException($"Booking {{msg.BookingId}} chưa kịp tạo, retry!");

        if (booking.Status != BookingStatus.Pending) return;

        booking.MarkAsAwaitingPayment();
        await db.SaveChangesAsync(context.CancellationToken);
    }
}

public class ConfirmBookingConsumer
    (IApplicationDbContext db)
    : IConsumer<ConfirmBookingCommand>
{
    public async Task Consume(ConsumeContext<ConfirmBookingCommand> context)
    {
        var msg = context.Message;
        var bookingId = BookingId.Of(msg.BookingId);
        var booking = await db.Bookings
            // để lấy đc item ra bắn event trong Confirm
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == bookingId
                , context.CancellationToken)
            ?? throw new InvalidOperationException($"Booking {{msg.BookingId}} chưa kịp tạo, retry!");

        if (booking.Status == BookingStatus.Confirmed) return;

        booking.Confirm(msg.ConfirmedAt);
        await db.SaveChangesAsync(context.CancellationToken);
    }
}

public class FailBookingConsumer
    (IApplicationDbContext db)
    : IConsumer<FailBookingCommand>
{
    public async Task Consume(ConsumeContext<FailBookingCommand> context)
    {
        var msg = context.Message;
        var bookingId = BookingId.Of(msg.BookingId);
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId, context.CancellationToken)
            ?? throw new InvalidOperationException($"Booking {{msg.BookingId}} chưa kịp tạo, retry!");
        if (booking.Status is not (BookingStatus.Pending or BookingStatus.AwaitingPayment)) return;

        booking.MarkAsFailed(msg.Reason);
        await db.SaveChangesAsync(context.CancellationToken);
    }
}
