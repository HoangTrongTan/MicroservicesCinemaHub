namespace BuildingBlocks.Messaging.Events;

// --- VOUCHER COMMANDS / EVENTS (Pricing.Grpc hoặc Pricing Workker)
public record RedeemVoucherCommand(Guid BookingId, Guid CustomerId, string VoucherCode) : IntegrationEvent;
public record VoucherRedeemedEvent(Guid BookingId, string VoucherCode) : IntegrationEvent;
public record VoucherRedeemFailedEvent(Guid BookingId, string VoucherCode, string Reason) : IntegrationEvent;
public record ReleaseVoucherCommand(Guid BookingId, Guid CustomerId, string VoucherCode) : IntegrationEvent;

// --- PAYMENT COMMANDS / EVENTS ---
public record ProcessPaymentCommand(
    Guid BookingId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    string IdempotencyKey) : IntegrationEvent;
public record PaymentRefundedEvent
    (Guid BookingId, Guid PaymentId, decimal RefundedAmount, DateTimeOffset RefundedAt) 
    : IntegrationEvent;

// ---SEATING COMMANDS --- 
public record ConfirmSeatsCommand
    (Guid BookingId, Guid ShowtimeId, Guid CustomerId, List<string> SeatCodes)
    : IntegrationEvent;
public record ReleaseSeatsCommand
    (Guid BookingId, Guid ShowtimeId, Guid CustomerId, List<string> SeatCodes, string Reason)
    : IntegrationEvent;

// --- BOOKING INTERNAL SAGA COMMANDS ---
public record MarkBookingAwaitingPaymentCommand
    (Guid BookingId) : IntegrationEvent;
public record ConfirmBookingCommand
    (Guid BookingId, DateTimeOffset ConfirmedAt) : IntegrationEvent;
public record FailBookingCommand
    (Guid BookingId, string Reason) : IntegrationEvent;

// ---TIMEOUT MESSAGE --- 
public record BookingPaymentTimeout(Guid BookingId);

// ---SHOWTIME CANCELLED (MOVIE.API -> BOOKING.API -> Payment & Notification) ---
public record ShowtimeCancelledEvent(Guid ShowtimeId, string MovieTitle, DateTimeOffset ShowtimeStart, string Reason)
    : IntegrationEvent;