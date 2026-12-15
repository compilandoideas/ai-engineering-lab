using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Application.Publishing.SendReply;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;

/// <summary>
/// Applies a person's verdict: records the decision, authorizes the exact text a person approved and,
/// for an edit, sends the person's version through the one send path. An edit that changes nothing
/// counts as an approval; an edit that breaks a deterministic rule fails with
/// <see cref="RunErrors.EditRefused"/> before anything is recorded, so the review stays pending. The
/// agent adapter only relays the returned <see cref="ApplyVerdictResponse"/> to the agent.
/// </summary>
internal sealed class ApplyVerdictCommandHandler(
    IApprovalLedger ledger,
    IReviewHistory reviews,
    IAuditLog audit,
    IPublishPolicy policy,
    ICommandHandler<SendReplyCommand, string> sender)
    : ICommandHandler<ApplyVerdictCommand, ApplyVerdictResponse>
{
    public async Task<Result<ApplyVerdictResponse>> Handle(ApplyVerdictCommand command, CancellationToken cancellationToken)
    {
        var (prompt, verdict) = (command.Prompt, command.Verdict);
        if (verdict.EditedText is { } edited)
        {
            if (edited == prompt.Text)
            {
                verdict = HumanVerdict.Approve(verdict.Reviewer);
            }
            else if (await policy.CheckHumanEditAsync(ProposedReply.Create(prompt.TicketId, edited), cancellationToken) is { } refused)
            {
                return Result.Failure<ApplyVerdictResponse>(RunErrors.EditRefused(refused));
            }
        }

        return await ApplyAsync(prompt, verdict, cancellationToken);
    }

    private async Task<ApplyVerdictResponse> ApplyAsync(ApprovalPrompt prompt, HumanVerdict verdict, CancellationToken cancellationToken)
    {
        var reply = ProposedReply.Create(prompt.TicketId, prompt.Text);
        if (verdict.EditedText is { } text)
        {
            return new ApplyVerdictResponse(false, await SendEditAsync(prompt, reply, verdict, text, cancellationToken));
        }

        await audit.RecordAsync(verdict.Approved ? "human-approved" : "human-rejected", prompt.CallId, reply.TicketId, reply.Key.TextHash,
            prompt.Recipient, prompt.Channel.ToString(), verdict.Approved ? "Approved" : "Rejected",
            prompt.Decision.Stage.ToString(), verdict.Reason, verdict.Reviewer, cancellationToken);

        if (verdict.Approved)
        {
            await ledger.AuthorizeAsync(reply.Key, verdict.Reviewer, cancellationToken);
        }
        else
        {
            await reviews.RecordRejectionAsync(reply.Key, verdict.Reason, cancellationToken);
        }

        return new ApplyVerdictResponse(verdict.Approved, verdict.Reason);
    }

    // The agent framework replays the agent's own call on approval, never edited arguments, so the
    // reviewer's text is sent here through the same send path, and the agent's call is answered as
    // replaced. Its draft counts as rejected: any later draft on this ticket goes to a person too.
    private async Task<string> SendEditAsync(
        ApprovalPrompt prompt,
        ProposedReply reply,
        HumanVerdict verdict,
        string text,
        CancellationToken cancellationToken)
    {
        var edited = ProposedReply.Create(reply.TicketId, text);
        await audit.RecordAsync("human-edited", prompt.CallId, reply.TicketId, edited.Key.TextHash, prompt.Recipient, prompt.Channel.ToString(),
            "Edited", prompt.Decision.Stage.ToString(), verdict.Reason, verdict.Reviewer, cancellationToken);
        await reviews.RecordRejectionAsync(reply.Key, "Replaced by the reviewer's edited text.", cancellationToken);
        await ledger.AuthorizeAsync(edited.Key, verdict.Reviewer, cancellationToken);
        var result = (await sender.Handle(new SendReplyCommand(reply.TicketId, text, prompt.CallId), cancellationToken)).Value;
        return $"The reviewer edited your reply and sent their version ({result}). Do not send another reply.";
    }
}
