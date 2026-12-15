using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Approval;

/// <summary>An in-process reviewer: used by the designed scenarios and the tests, not by the HTTP host.</summary>
public interface IHumanApprover
{
    Task<HumanVerdict> ReviewAsync(ApprovalPrompt prompt, CancellationToken cancellationToken);
}
