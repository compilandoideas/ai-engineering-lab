using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>
/// A person's verdict. With EditedText the person approves their own version instead of the
/// agent's: it passes the deterministic rules again (not the judge) and the person answers for it.
/// </summary>
public sealed class HumanVerdict : ValueObject
{
    private HumanVerdict(bool approved, string reason, string reviewer, string? editedText)
    {
        Approved = approved;
        Reason = reason;
        Reviewer = reviewer;
        EditedText = editedText;
    }

    public bool Approved { get; }

    public string Reason { get; }

    public string Reviewer { get; }

    public string? EditedText { get; }

    public static HumanVerdict Approve(string reviewer) => new(true, "Approved by reviewer.", reviewer, null);

    public static HumanVerdict Edit(string reviewer, string text) => new(true, "Edited and approved by reviewer.", reviewer, text);

    public static HumanVerdict Reject(string reviewer, string reason) => new(false, reason, reviewer, null);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Approved;
        yield return Reason;
        yield return Reviewer;
        yield return EditedText;
    }
}
