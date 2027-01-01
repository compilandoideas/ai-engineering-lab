namespace HitlSendReply.Web.Client.Review;

/// <summary>
/// Who is reviewing in this browser. There is no sign-in: the person picks one of the demo
/// reviewers and every decision is recorded under that name. It is a declared identity, not a
/// proven one: it shows where the reviewer goes in the audit, not that the caller is that person.
/// </summary>
public sealed class ReviewerSession
{
    public static readonly IReadOnlyList<string> Reviewers =
    [
        "reviewer@example.com",
        "camila.rojas@example.com",
        "diego.fuentes@example.com",
    ];

    public string Current { get; private set; } = Reviewers[0];

    /// <summary>Only a known reviewer can be picked; anything else leaves the current one.</summary>
    public void Pick(string? reviewer)
    {
        if (reviewer is not null && Reviewers.Contains(reviewer))
            Current = reviewer;
    }
}
