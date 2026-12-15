using HitlSendReply.Contracts.Replies.InboundEmails;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Runs;

/// <summary>What each email id produced: the first delivery wins.</summary>
public interface IInboundEmailLog
{
    /// <summary>
    /// Runs <paramref name="register"/> only for an email id not seen before and keeps its result;
    /// otherwise returns the first result, marked as a duplicate.
    /// </summary>
    Task<(InboundEmailResult Result, bool Duplicate)> GetOrRegisterAsync(
        string emailId,
        Func<Task<InboundEmailResult>> register,
        CancellationToken cancellationToken = default);
}
