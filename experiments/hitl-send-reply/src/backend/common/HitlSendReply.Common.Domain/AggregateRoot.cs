namespace HitlSendReply.Common.Domain;

/// <summary>
/// The entity a consistency boundary is reached through. It records the domain events of its
/// changes; whoever saves it reads them and then clears them.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId>, IHasDomainEvents
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id) : base(id)
    {
    }

    protected AggregateRoot()
    {
    }

    /// <summary>
    /// Which saved state this object was read from. The store changes it on every save and refuses
    /// a save that carries an older one: someone else saved in between (optimistic concurrency).
    /// </summary>
    public uint Version { get; private set; }

    // A snapshot, not a live view: the reader clears the list after reading it.
    public IReadOnlyCollection<IDomainEvent> DomainEvents => [.. _domainEvents];

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }
}
