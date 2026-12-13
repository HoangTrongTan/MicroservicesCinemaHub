namespace Booking.Application.Bookings.Queries.GetBookingsByCustomer;
public record GetBookingsByCustomerQuery(Guid CustomerId) : IQuery<List<BookingDto>>;
internal class GetBookingsByCustomerHandler
    (IApplicationDbContext dbContext)
    : IQueryHandler<GetBookingsByCustomerQuery, List<BookingDto>>
{
    public async Task<List<BookingDto>> Handle(GetBookingsByCustomerQuery query, CancellationToken ct)
    {
        var customerId = CustomerId.Of(query.CustomerId);

        var bookings = await dbContext.Bookings
            .AsNoTracking()
            .Include(b => b.Items)
            .Where(b => b.CustomerId == customerId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);

        return bookings.Select(b => b.ToDto()).ToList();
    }
}