namespace Payment.API.Data;

public class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PaymentTransaction> Payments => Set<PaymentTransaction>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payment");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // 3 helper của Masstransit sử dụng để build Transactional Outbox, Inbox Parrten.
        modelBuilder.AddInboxStateEntity(c => c.ToTable("InboxState", "payment"));
        modelBuilder.AddOutboxStateEntity(c => c.ToTable("OutboxState", "payment"));
        modelBuilder.AddOutboxMessageEntity(c => c.ToTable("OutboxMessage", "payment"));

        base.OnModelCreating(modelBuilder);
    }
}