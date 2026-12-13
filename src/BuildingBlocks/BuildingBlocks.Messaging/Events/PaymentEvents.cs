namespace BuildingBlocks.Messaging.Events;

public record PaymentSucceededEvent(
    Guid PaymentId,
    Guid BookingId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    DateTimeOffset PaidAt) : IntegrationEvent;

public record PaymentFailedEvent(
    Guid PaymentId,
    Guid BookingId,
    Guid CustomerId,
    string Reason,
    DateTimeOffset FailedAt) : IntegrationEvent;