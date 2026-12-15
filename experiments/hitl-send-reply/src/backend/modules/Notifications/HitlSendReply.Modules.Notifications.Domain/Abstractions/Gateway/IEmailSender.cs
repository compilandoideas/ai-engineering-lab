using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;

/// <summary>Hands a delivery's email to the mail server. A failure is a result, not an exception.</summary>
public interface IEmailSender
{
    Task<Result> SendAsync(Delivery delivery, CancellationToken cancellationToken = default);
}
