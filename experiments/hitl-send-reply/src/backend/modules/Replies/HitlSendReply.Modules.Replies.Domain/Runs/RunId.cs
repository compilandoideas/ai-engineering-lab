using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>Which run. Not interchangeable with the id of a ticket.</summary>
public readonly record struct RunId(string Value) : IEntityId
{
    public static RunId New() => new(Guid.NewGuid().ToString("n"));

    public override string ToString() => Value ?? "";
}
