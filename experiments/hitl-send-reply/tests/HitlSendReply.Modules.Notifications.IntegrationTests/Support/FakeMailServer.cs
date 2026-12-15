using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;

namespace HitlSendReply.Modules.Notifications.IntegrationTests.Support;

/// <summary>
/// A mail server in memory: it keeps what it takes and refuses every email to an address that starts
/// with "bounce", counting each try.
/// </summary>
public sealed class FakeMailServer : IEmailSender
{
    private readonly List<Delivery> _taken = [];
    private readonly List<string> _tries = [];

    public Task<Result> SendAsync(Delivery delivery, CancellationToken cancellationToken = default)
    {
        lock (_taken)
        {
            _tries.Add(delivery.Recipient);
            if (delivery.Recipient.StartsWith("bounce", StringComparison.Ordinal))
            {
                return Task.FromResult(Result.Failure(DeliveryErrors.MailServer("550 mailbox unavailable")));
            }

            _taken.Add(delivery);
            return Task.FromResult(Result.Success());
        }
    }

    public IReadOnlyList<Delivery> TakenFor(string runId)
    {
        lock (_taken)
        {
            return [.. _taken.Where(d => d.RunId == runId)];
        }
    }

    public int TriesFor(string recipient)
    {
        lock (_taken)
        {
            return _tries.Count(r => r == recipient);
        }
    }
}
