using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Approval;

/// <summary>
/// Who authorized which exact text. The send path refuses anything that is not here, so even
/// a call that slips past the framework's approval step cannot publish unreviewed text.
/// </summary>
public interface IApprovalLedger
{
    void Authorize(ReplyKey key, string authorizedBy);

    bool TryGetAuthorizer(ReplyKey key, out string authorizedBy);
}
