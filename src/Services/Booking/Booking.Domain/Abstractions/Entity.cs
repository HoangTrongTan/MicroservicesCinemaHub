namespace Booking.Domain.Abstractions;

public abstract class Entity<TId> where TId : notnull
{
    //! báo compiler "tao biết nó null lúc đầu, kệ tao" 😂
    public TId Id { get; protected set; } = default!;

    // Constructor rỗng protected phục vụ EF core materialize object từ DB
    protected Entity() { }
    protected Entity(TId id) => Id = id;
}

public interface IAggregate
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }
    IDomainEvent[] ClearDomainEvents();
}

public abstract class Aggregate<TId> : Entity<TId>, IAggregate where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];
    protected Aggregate() { }
    protected Aggregate(TId id) : base(id) { }
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public IDomainEvent[] ClearDomainEvents()
    {
        var dequeued = _domainEvents.ToArray();
        _domainEvents.Clear();
        return dequeued;
    }
}