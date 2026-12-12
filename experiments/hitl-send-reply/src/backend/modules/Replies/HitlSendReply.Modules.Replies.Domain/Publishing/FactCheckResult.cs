namespace HitlSendReply.Modules.Replies.Domain.Publishing;

public sealed record FactCheckResult(IReadOnlyList<string> Issues)
{
    public bool Verified => Issues.Count == 0;
}
