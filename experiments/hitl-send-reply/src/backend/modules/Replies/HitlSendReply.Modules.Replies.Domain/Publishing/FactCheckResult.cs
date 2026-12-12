using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>The claims in a draft that do not match the order. None means the draft is verified.</summary>
public sealed class FactCheckResult : ValueObject
{
    private FactCheckResult(IReadOnlyList<string> issues) => Issues = issues;

    public IReadOnlyList<string> Issues { get; }

    public bool Verified => Issues.Count == 0;

    public static FactCheckResult Create(IReadOnlyList<string> issues) => new([.. issues]);

    protected override IEnumerable<object?> GetEqualityComponents() => Issues;
}
