using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

public static class RunErrors
{
    public static Error NotFound(RunId runId) => Error.NotFound("Runs.NotFound", $"Run '{runId}' does not exist.");

    public static Error Starting(string? startError) =>
        Error.Conflict("Runs.Starting", startError ?? "The run is still starting: nothing to review yet.");

    public static Error NoPendingReview(string callId) =>
        Error.Conflict("Runs.NoPendingReview", $"No pending review '{callId}' on this run.");

    public static Error ReplyNotSent(RunId runId, TicketId ticketId, string textHash) =>
        Error.NotFound("Runs.ReplyNotSent", $"Run '{runId}' sent no reply '{ticketId}:{textHash}'.");

    // The verdict was taken and the agent broke while it continued: the run is over, as failed.
    public static Error ResumeFailed(RunId runId, string reason) =>
        Error.Conflict("Runs.ResumeFailed", $"Run '{runId}' failed while it continued after the review: {reason}");

    // Nothing was sent and the review is still pending: the reviewer fixes the text and tries again.
    public static Error EditRefused(PolicyDecision decision) =>
        new($"Runs.EditRefused.{decision.Stage}", decision.Reason, ErrorType.Unprocessable);
}
