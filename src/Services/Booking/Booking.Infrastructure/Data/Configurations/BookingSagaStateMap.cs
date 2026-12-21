namespace Booking.Infrastructure.Data.Configurations;

public class BookingSagaStateMap : SagaClassMap<BookingSagaState>
{
    protected override void Configure(EntityTypeBuilder<BookingSagaState> entity, ModelBuilder model)
    {
        entity.ToTable("BookingSagaStates", schema: "booking");
        entity.Property(x => x.CurrentState).HasMaxLength(64).IsRequired();
        entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        entity.Property(x => x.VoucherCode).HasMaxLength(50);
        entity.Property(x => x.FailureReason).HasMaxLength(500);
        entity.Property(x => x.TotalAmount).HasPrecision(18, 2);

        //Postgres hỗ trợ kiểu text[]
        entity.Property(x => x.SeatCodes).HasColumnType("text[]");

        entity.Property(x => x.RowVersion).IsRowVersion();
    }
}