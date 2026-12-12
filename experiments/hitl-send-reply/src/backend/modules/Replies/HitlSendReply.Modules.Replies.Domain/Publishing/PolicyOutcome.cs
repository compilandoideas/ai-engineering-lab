namespace HitlSendReply.Modules.Replies.Domain.Publishing;

public enum PolicyOutcome
{
    /// <summary>Rejected by the application. No human is asked.</summary>
    Block,

    /// <summary>A human must see the exact text, recipient and channel.</summary>
    NeedsHuman,

    /// <summary>Every verifiable condition passed and the judge raised nothing.</summary>
    AutoSend,
}
