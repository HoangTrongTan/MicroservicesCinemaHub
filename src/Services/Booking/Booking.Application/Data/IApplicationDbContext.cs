namespace Booking.Application.Data;

public interface IApplicationDbContext
{
    DbSet<BookingEntity> Bookings { get; }
    DbSet<BookingItem> BookingItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}