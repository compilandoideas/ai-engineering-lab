using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>
/// The judge's output is a signal, not an authorization. <see cref="Clear"/> only means
/// "I see no reason to escalate"; the policy still has to verify everything else.
/// </summary>
public sealed class JudgeSignal : ValueObject
{
    private JudgeSignal(bool escalate, JudgeCategory category, string rationale)
    {
        Escalate = escalate;
        Category = category;
        Rationale = rationale;
    }

    public bool Escalate { get; }

    public JudgeCategory Category { get; }

    public string Rationale { get; }

    public static JudgeSignal Clear(string rationale = "No commitment, fault, legal topic or ambiguity found.") =>
        new(false, JudgeCategory.None, rationale);

    public static JudgeSignal EscalateFor(JudgeCategory category, string rationale) =>
        new(true, category, rationale);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Escalate;
        yield return Category;
        yield return Rationale;
    }
}
