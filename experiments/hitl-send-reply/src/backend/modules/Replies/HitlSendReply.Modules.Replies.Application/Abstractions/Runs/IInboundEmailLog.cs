using HitlSendReply.Contracts.Replies.InboundEmails;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Runs;

/// <summary>What each email id produced: the first delivery wins.</summary>
public interface IInboundEmailLog
{
    /// <summary>
    /// Runs <paramref name="register"/> only for an email id not seen before and keeps its result;
    /// otherwise returns the first result with <paramref name="duplicate"/> set.
    /// </summary>
    InboundEmailResult GetOrRegister(string emailId, Func<InboundEmailResult> register, out bool duplicate);
}
