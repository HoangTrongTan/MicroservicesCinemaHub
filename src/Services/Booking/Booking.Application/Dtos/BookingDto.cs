namespace Booking.Application.Dtos;

public record BookingItemDto (
    Guid Id,
    string SeatCode,
    string SeatType,
    decimal OriginalPrice,
    decimal FinalPrice,
    string Currency);

public record BookingDto (
    Guid Id,
    string Code,
    Guid CustomerId,
    Guid ShowtimeId,
    Guid MovieId,
    Guid AuditoriumId,
    DateTimeOffset ShowtimeStart,
    string Status,
    decimal TotalAmount,
    decimal DiscountAmount,
    decimal RefundedAmount,
    string Currency,
    string? VoucherCode,
    string? CancellationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CancelledAt,
    List<BookingItemDto> Items);

public static class BookingMappings
{
    public static BookingDto ToDto(this BookingEntity b) => new(
        b.Id.Value,
        b.Code.Value,
        b.CustomerId.Value,
        b.ShowtimeId.Value,
        b.MovieId.Value,
        b.AuditoriumId.Value,
        b.ShowtimeStart,
        b.Status.ToString(),
        b.TotalAmount.Amount,
        b.DiscountAmount.Amount,
        b.RefundedAmount.Amount,
        b.TotalAmount.Currency,
        b.VoucherCode,
        b.CancellationReason,
        b.CreatedAt,
        b.ExpiresAt,
        b.ConfirmedAt,
        b.CancelledAt,
        b.Items.Select(i => new BookingItemDto(
            i.Id.Value,
            i.SeatCode,
            i.SeatType,
            i.OriginalPrice.Amount,
            i.FinalPrice.Amount,
            i.FinalPrice.Currency)).ToList());
}