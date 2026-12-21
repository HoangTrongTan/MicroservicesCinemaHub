namespace Booking.Application.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<BookingEntity>
{
    public void Configure(EntityTypeBuilder<BookingEntity> builder)
    {
        builder.ToTable("Bookings", schema: "booking");

        builder.HasKey(b => b.Id);

        // 1. Strongly-Typed IDs (Bắt buộc ValueGenerateNever(báo cho EFcore kh để DB tự sinh) cho ID tự sinh ở Domain)
        // HasConversion dạy EF Core cách chuyển đổi qua lại giữa kiểu C# và kiểu lưu trong DB
        // id => id.Value,           // ① C# → DB: lấy Guid bên trong ra
        // val => BookingId.Of(val)  // ② DB → C#: bọc Guid lại thành BookingId
        builder.Property(b => b.Id)
            .HasConversion(id => id.Value, val => BookingId.Of(val))
            .ValueGeneratedNever();

        builder.Property(b => b.CustomerId)
            .HasConversion(id => id.Value, val => CustomerId.Of(val))
            .IsRequired();

        builder.Property(b => b.ShowtimeId)
            .HasConversion(id => id.Value, val => ShowtimeId.Of(val))
            .IsRequired();

        builder.Property(b => b.MovieId)
            .HasConversion(id => id.Value, val => MovieId.Of(val))
            .IsRequired();

        builder.Property(b => b.AuditoriumId)
            .HasConversion(id => id.Value, val => AuditoriumId.Of(val))
            .IsRequired();

        builder.Property(b => b.FailureReason)
            .HasMaxLength(500);

        // 2. BookingCode & Enum dạng string (đọc DB cho hiểu, tránh số 0, 1, 2, 3 mù mờ)
        builder.Property(b => b.Code)
            .HasConversion(code => code.Value, val => BookingCode.Of(val))
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(b => b.Code).IsUnique();

        // generic HasConversion<TTargetType> — cách viết tắt dành riêng cho enum
        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(b => b.VoucherCode).HasMaxLength(50);
        builder.Property(b => b.CancellationReason).HasMaxLength(500);

        // 3. Value Object Money -> tách cột rõ ràng
        // Money cần lưu 2 giá trị (Amount, Currency) nhưng kh tạo bảng mới, tách cột riêng
        builder.OwnsOne(b => b.TotalAmount, m =>
        {
            //18 tổng chữ số, 2 tổng số sau dấu phẩy
            m.Property(p => p.Amount).HasColumnName("TotalAmount").HasPrecision(18, 2).IsRequired();
            m.Property(p => p.Currency).HasColumnName("TotalCurrency").HasMaxLength(3).IsRequired();
        });

        builder.OwnsOne(b => b.DiscountAmount, m =>
        {
            m.Property(p => p.Amount).HasColumnName("DiscountAmount").HasPrecision(18, 2).IsRequired();
            m.Property(p => p.Currency).HasColumnName("DiscountCurrency").HasMaxLength(3).IsRequired();
        });

        builder.OwnsOne(b => b.RefundedAmount, m =>
        {
            m.Property(p => p.Amount).HasColumnName("RefundedAmount").HasPrecision(18, 2).IsRequired();
            m.Property(p => p.Currency).HasColumnName("RefundedCurrency").HasMaxLength(3).IsRequired();
        });

        // 4. Child Entity dùng privatr banking field (_items)
        builder.HasMany(b => b.Items)
            .WithOne()
            .HasForeignKey(i => i.BookingId)
            .OnDelete(DeleteBehavior.Cascade); // Cascade xóa thằng cha thì xóa hết thằng con

        builder.Navigation(b => b.Items) // "Items" là navigation property tới BookingItem
            .UsePropertyAccessMode(PropertyAccessMode.Field); // chọn cách EF Core đọc/ghi vào property đó

        // 5. Vú khí Postgres #1: Optimistic Concurrency bằng cột hệ thống xmin (0 tốn thêm cột)
        // uint kh nhận số âm
        // khi insert, update RowVersion tự động tăng thêm 1
        builder.Property<uint>("RowVersion").IsRowVersion();

        // 6. Vũ khí Postgres #2: Partial Unique Index chặn Double-click tạo 2 đơn pending trùng nhau
        //tạo một unique index trên 2 cột ShowtimeId +CustomerId, nhưng chỉ áp dụng cho các dòng có Status = 'Pending'
        builder.HasIndex(b => new { b.ShowtimeId, b.CustomerId })
            .HasFilter("\"Status\" IN ('Pending', 'AwaitingPayment')")
            .IsUnique();

        // Index phục vụ query danh sách vé của khách & background job quét đơn hết hạn
        builder.HasIndex(b => b.CustomerId);
        builder.HasIndex(b => new { b.Status, b.ExpiresAt }); //composite index
    }
}