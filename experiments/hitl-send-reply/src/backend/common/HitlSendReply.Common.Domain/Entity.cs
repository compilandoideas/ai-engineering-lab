namespace HitlSendReply.Common.Domain;

/// <summary>
/// An object with identity: two entities are the same when they have the same type and Id, whatever
/// their other values. An entity without an Id yet (transient) is only equal to itself.
/// </summary>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : notnull
{
    protected Entity(TId id)
    {
        if (EqualityComparer<TId>.Default.Equals(id, default!))
        {
            throw new ArgumentException("Entity Id cannot be the default value.", nameof(id));
        }

        Id = id;
    }

    protected Entity()
    {
    }

    public TId Id { get; protected init; } = default!;

    public bool IsTransient => EqualityComparer<TId>.Default.Equals(Id, default!);

    public bool Equals(Entity<TId>? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (GetType() != other.GetType() || IsTransient || other.IsTransient)
        {
            return false;
        }

        return EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public sealed override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    // A transient entity has no Id yet: its identity is its reference.
    public sealed override int GetHashCode() =>
        IsTransient ? base.GetHashCode() : HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}
