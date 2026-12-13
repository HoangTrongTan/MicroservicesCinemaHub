namespace Payment.API.Data.Configurations;

public class PaymentTransactionConfigurations : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions", "payment");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.RefundedAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.Currency).HasMaxLength(3).IsRequired();

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(p => p.ExternalTransactionId).HasMaxLength(100);
        builder.Property(p => p.FailureReason).HasMaxLength(500);

        // Chốt chặn 1: Idempotency chỉ xử lý duy nhất 1 lần (chống retry/Double click)
        builder.HasIndex(p => p.IdempotencyKey).IsUnique();

        // chốt chặn 2: booking không thể thanh toán thành công 2 lần (dù gửi 2 idempotency khác nhau)
        builder.HasIndex(p => p.BookingId)
            .HasFilter("\"Status\" = 'Succeeded'")
            .IsUnique();

        builder.Property<uint>("RowVersion").IsRowVersion();
    }
}