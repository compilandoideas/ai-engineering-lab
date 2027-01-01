using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using ContractRunMode = HitlSendReply.Contracts.Replies.Runs.RunMode;
using RunStatus = HitlSendReply.Contracts.Replies.Runs.RunStatus;

namespace HitlSendReply.Modules.Replies.Application.Runs.GetRun;

/// <summary>
/// Explicit translation of a run into the contract the inbox reads, written by hand as in Bkti
/// (no AutoMapper): a mapping by convention copies what matches by name and says nothing about
/// what does not, while here a new field that is not mapped shows when reading the file. The
/// system's types never cross the HTTP boundary; only the contract does.
/// </summary>
internal static class RunDtoMappings
{
    public static RunDto ToDto(this Run run, IReadOnlyList<AuditEntry> audit) =>
        new(
            run.Id.Value,
            ToContract(run.Mode),
            run.Scenario,
            run.TicketId.Value,
            run.CustomerMessage,
            ToContract(run.Status),
            run.PendingReviews.Select(ToDto).ToList(),
            run.Sent.Select(ToDto).ToList(),
            audit.Select(ToDto).ToList(),
            run.FinalText,
            run.Error,
            new ModelUsageDto(run.ModelCalls, run.InputTokens, run.OutputTokens, run.ModelMilliseconds),
            new RunProvenanceDto(run.AgentModel, run.JudgeModel, run.PromptVersion));

    public static PendingReviewDto ToDto(this ApprovalPrompt review) =>
        new(
            review.CallId,
            review.TicketId.Value,
            review.Recipient,
            review.Channel.ToString(),
            review.Text,
            new DecisionDto(
                review.Decision.Outcome.ToString(),
                review.Decision.Stage.ToString(),
                review.Decision.Reason));

    public static SentReplyDto ToDto(this SentReply sent) =>
        new(
            sent.Key.TicketId.Value,
            sent.Recipient,
            sent.Channel.ToString(),
            sent.Text,
            sent.Key.TextHash,
            sent.SentAt,
            sent.Delivery.ToString(),
            sent.DeliveryError);

    public static AuditEntryDto ToDto(this AuditEntry entry) =>
        new(
            entry.At,
            entry.Event,
            entry.CallId,
            entry.TicketId,
            entry.TextHash,
            entry.Recipient,
            entry.Channel,
            entry.Outcome,
            entry.Stage,
            entry.Reason,
            entry.Actor);

    private static ContractRunMode ToContract(Domain.Runs.RunMode mode) => mode switch
    {
        Domain.Runs.RunMode.Live => ContractRunMode.Live,
        _ => ContractRunMode.Scenario,
    };

    private static RunStatus ToContract(Domain.Runs.RunStatus status) => status switch
    {
        Domain.Runs.RunStatus.Starting => RunStatus.Starting,
        Domain.Runs.RunStatus.AwaitingReview => RunStatus.AwaitingReview,
        Domain.Runs.RunStatus.Completed => RunStatus.Completed,
        _ => RunStatus.Failed,
    };
}
