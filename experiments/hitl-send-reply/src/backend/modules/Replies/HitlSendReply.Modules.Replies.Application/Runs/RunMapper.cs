using HitlSendReply.Contracts.Replies;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Runs;
using RunStatus = HitlSendReply.Contracts.Replies.RunStatus;

namespace HitlSendReply.Modules.Replies.Application.Runs;

/// <summary>The system's types never cross the HTTP boundary; only the contract does.</summary>
public static class RunMapper
{
    public static RunDto ToDto(RunEntry entry)
    {
        var run = entry.Run;
        return new RunDto(
            run.Id,
            ToContract(entry.Session.Mode),
            entry.Session.Scenario,
            run.TicketId,
            run.CustomerMessage,
            ToContract(run.Status),
            run.PendingReviews.Select(p => new PendingReviewDto(p.CallId, p.TicketId, p.Recipient, p.Channel.ToString(), p.Text,
                new DecisionDto(p.Decision.Outcome.ToString(), p.Decision.Stage.ToString(), p.Decision.Reason))).ToList(),
            run.Sent.Select(s => new SentReplyDto(s.Key.TicketId, s.Recipient, s.Channel.ToString(), s.Text, s.Key.TextHash, s.SentAt)).ToList(),
            entry.Session.Audit.Entries.Select(a => new AuditEntryDto(a.At, a.Event, a.CallId, a.TicketId, a.TextHash, a.Recipient,
                a.Channel, a.Outcome, a.Stage, a.Reason, a.Actor)).ToList(),
            run.FinalText,
            run.Error);
    }

    private static RunMode ToContract(RunSessionMode mode) => mode switch
    {
        RunSessionMode.Live => RunMode.Live,
        _ => RunMode.Scenario,
    };

    private static RunStatus ToContract(Domain.Runs.RunStatus status) => status switch
    {
        Domain.Runs.RunStatus.Starting => RunStatus.Starting,
        Domain.Runs.RunStatus.AwaitingReview => RunStatus.AwaitingReview,
        Domain.Runs.RunStatus.Completed => RunStatus.Completed,
        _ => RunStatus.Failed,
    };
}
