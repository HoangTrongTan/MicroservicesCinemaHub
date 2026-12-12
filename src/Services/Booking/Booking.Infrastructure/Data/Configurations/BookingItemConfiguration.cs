namespace Booking.Application.Data.Configurations;

public class BookingItemConfiguration : IEntityTypeConfiguration<BookingItem>
{
    public void Configure(EntityTypeBuilder<BookingItem> builder)
    {
        builder.ToTable("BookingItems", schema: "booking");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasConversion(id => id.Value, val => BookingItemId.Of(val))
            .ValueGeneratedNever();

        builder.Property(i => i.BookingId)
            .HasConversion(id => id.Value, val => BookingId.Of(val))
            .IsRequired();

        builder.Property(i => i.SeatCode).HasMaxLength(10).IsRequired();
        builder.Property(i => i.SeatType).HasMaxLength(20).IsRequired();

        builder.OwnsOne(i => i.OriginalPrice, m =>
        {
            m.Property(p => p.Amount).HasColumnName("OriginalPrice").HasPrecision(18, 2).IsRequired();
            m.Property(p => p.Currency).HasColumnName("OriginalCurrency").HasMaxLength(3).IsRequired();
        });

        builder.OwnsOne(i => i.FinalPrice, m =>
        {
            m.Property(p => p.Amount).HasColumnName("FinalPrice").HasPrecision(18, 2).IsRequired();
            m.Property(p => p.Currency).HasColumnName("FinalCurrency").HasMaxLength(3).IsRequired();
        });

        // Trong 1 đơn hàng không thể có 2 dòng trùng cùng 1 ghế
        // Khi thêm data mà bị trùng BookingId, SeatCode index sẽ hoạt động
        builder.HasIndex(i => new { i.BookingId, i.SeatCode }).IsUnique();
    }
}