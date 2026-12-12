namespace Booking.Application.Data.Interceptors;

public class DispatchDomainEventsInterceptor(IPublisher publisher) : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await DispatchDomainEventsAsync(eventData?.Context, cancellationToken);
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private async Task DispatchDomainEventsAsync(DbContext? context, CancellationToken cancellationToken)
    {
        if (context is null) return;

        // Dùng vòng lặp while trong trường hợp Handler này lại trigger thêm Domain event mới
        while(true)
        {
            var aggregates = context.ChangeTracker
                .Entries<IAggregate>()
                .Where(e => e.Entity.DomainEvents.Count > 0)
                .Select(e => e.Entity)
                .ToList();

            if (aggregates.Count == 0) break;

            // Xóa sạch event trước khi bắn để tránh vòng lặp vô tận (Infinite loop)
            var domainEvents = aggregates
                .SelectMany(a => a.ClearDomainEvents())
                .ToList();

            foreach (var domainEvent in domainEvents)
            {
                var notificationType = typeof(DomainEventNotification<>) // // Trả ra DomainEventNotification<TDomainEvent> — chưa biết TDomainEvent là gì ?
                    .MakeGenericType(domainEvent.GetType()); // ví dụ: domainEvent.GetType() => BookingCreatedEvent, => kết quả: DomainEventNotification<BookingCreatedEvent>

                // DomainEventNotification<BookingCreatedEvent>(domainEvent)
                // Trả về kiểu object, nên phải ép về INotification để publish được
                var notification = (INotification)Activator.CreateInstance(notificationType, domainEvent)!;
                await publisher.Publish(notification, cancellationToken);
            }
        }
    }
}