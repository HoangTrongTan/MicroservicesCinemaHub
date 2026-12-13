namespace Booking.Application.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<BookingEntity> Bookings => Set<BookingEntity>();
    public DbSet<BookingItem> BookingItems => Set<BookingItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("booking");

        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // 3 helper của MassTransit sử dụng để build Transactional Inbox & Outbox Partern
        modelBuilder.AddInboxStateEntity(c => c.ToTable("InboxState", "booking")); // Ghi nhận message đã consume để RabbitMQ tránh gửi trùng
        modelBuilder.AddOutboxMessageEntity(c => c.ToTable("OutboxMessage", "booking")); // Lưu db với message trong cùng 1 transaction. Kết hợp background worker đẩy messgae ra RabbitMQ.
        modelBuilder.AddOutboxStateEntity(c => c.ToTable("OutboxState", "booking")); // Theo dõi tiến độ gửi outbox(xem đc message nào đã đc dispatch)

        base.OnModelCreating(modelBuilder);
    }
}