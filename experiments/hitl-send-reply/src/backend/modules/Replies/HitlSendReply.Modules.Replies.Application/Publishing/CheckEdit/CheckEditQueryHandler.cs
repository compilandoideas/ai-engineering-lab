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
    public async Task<Result<HumanVerdict>> Handle(CheckEditQuery query, CancellationToken cancellationToken)
    {
        var (prompt, verdict) = (query.Prompt, query.Verdict);
        if (verdict.EditedText is not { } edited)
        {
            return verdict;
        }

        if (edited == prompt.Text)
        {
            return HumanVerdict.Approve(verdict.Reviewer);
        }

        return await policy.CheckHumanEditAsync(ProposedReply.Create(prompt.TicketId, edited), cancellationToken) is { } refused
            ? Result.Failure<HumanVerdict>(RunErrors.EditRefused(refused))
            : verdict;
    }
}
