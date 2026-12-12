namespace HitlSendReply.Common.Domain;

/// <summary>
/// An object with no identity: two value objects are equal when their components are, in order.
/// </summary>
public abstract class ValueObject : IEquatable<ValueObject>
{
    /// <summary>Each value that takes part in equality. Order matters.</summary>
    protected abstract IEnumerable<object?> GetEqualityComponents();

    public bool Equals(ValueObject? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return GetType() == other.GetType() && GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());
    }

    public sealed override bool Equals(object? obj) => Equals(obj as ValueObject);

    public sealed override int GetHashCode()
    {
        HashCode hash = new();
        foreach (var component in GetEqualityComponents())
        {
            hash.Add(component);
        }

        return hash.ToHashCode();
    }

    public static bool operator ==(ValueObject? left, ValueObject? right) => Equals(left, right);

    public static bool operator !=(ValueObject? left, ValueObject? right) => !Equals(left, right);
}
