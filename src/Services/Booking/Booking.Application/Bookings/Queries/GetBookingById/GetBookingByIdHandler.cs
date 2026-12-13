namespace Booking.Application.Bookings.Queries.GetBookingById;
public record GetBookingByIdQuery(Guid BookingId) : IQuery<BookingDto>;
internal class GetBookingByIdHandler
    (IApplicationDbContext dbContext)
    : IQueryHandler<GetBookingByIdQuery, BookingDto>
{
    public async Task<BookingDto> Handle(GetBookingByIdQuery query, CancellationToken ct)
    {
        var bookingId = BookingId.Of(query.BookingId);

        var booking = await dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
            ?? throw new BookingNotFoundException(query.BookingId);

        return booking.ToDto();
    }
}