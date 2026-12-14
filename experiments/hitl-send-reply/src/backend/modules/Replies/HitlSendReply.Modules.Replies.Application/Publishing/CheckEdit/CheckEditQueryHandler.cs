using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;

namespace HitlSendReply.Modules.Replies.Application.Publishing.CheckEdit;

/// <summary>
/// Turns an edit that changes nothing into an approval, and refuses an edit that breaks a
/// deterministic rule. Runs before the review is taken, so a refused edit leaves it pending.
/// </summary>
internal sealed class CheckEditQueryHandler(IPublishPolicy policy) : IQueryHandler<CheckEditQuery, HumanVerdict>
{
    public Task<Result<HumanVerdict>> Handle(CheckEditQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(Check(query.Prompt, query.Verdict));

    private Result<HumanVerdict> Check(ApprovalPrompt prompt, HumanVerdict verdict)
    {
        if (verdict.EditedText is not { } edited)
        {
            return verdict;
        }

        if (edited == prompt.Text)
        {
            return HumanVerdict.Approve(verdict.Reviewer);
        }

        return policy.CheckHumanEdit(ProposedReply.Create(prompt.TicketId, edited)) is { } refused
            ? Result.Failure<HumanVerdict>(RunErrors.EditRefused(refused))
            : verdict;
    }
}
