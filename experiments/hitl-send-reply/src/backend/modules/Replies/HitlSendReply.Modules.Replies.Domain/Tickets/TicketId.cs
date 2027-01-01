using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>Which ticket ("T-1001"). Not interchangeable with the id of a run.</summary>
public readonly record struct TicketId(string Value) : IEntityId
{
    /// <summary>
    /// Whether both name the same ticket, however they were typed: a model, or a person in a subject,
    /// may write "t-1001 ". Equality stays exact; this is for ids that came from outside.
    /// </summary>
    public bool Matches(TicketId other) =>
        string.Equals(Value?.Trim(), other.Value?.Trim(), StringComparison.OrdinalIgnoreCase);

    public override string ToString() => Value ?? "";
}
