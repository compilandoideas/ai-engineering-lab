using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// Without a mail server (tests, a run without Aspire) every email is taken and kept here, in the
/// order it was sent.
/// </summary>
public sealed class InMemoryEmailSender : IEmailSender
{
    private readonly List<Delivery> _sent = [];

    public IReadOnlyList<Delivery> Sent
    {
        get
        {
            lock (_sent)
            {
                return [.. _sent];
            }
        }
    }

    public Task<Result> SendAsync(Delivery delivery, CancellationToken cancellationToken = default)
    {
        lock (_sent)
        {
            _sent.Add(delivery);
        }

        return Task.FromResult(Result.Success());
    }
}
