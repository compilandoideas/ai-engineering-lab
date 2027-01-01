using HitlSendReply.Inbox.Seeding;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HitlSendReply.Inbox.Ingestion;

/// <summary>
/// Whether the mail server's API answers, for /health. Degraded rather than unhealthy when it does
/// not: the poller tries again on its next turn, and the mailbox already saved can still be read.
/// </summary>
internal sealed class MailServerHealthCheck(IHttpClientFactory clients) : IHealthCheck
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Patience);

        try
        {
            using var http = clients.CreateClient(DemoMailbox.MailServerClient);
            using var response = await http.GetAsync("api/v1/info", limit.Token);

            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Degraded($"The mail server answers {(int)response.StatusCode}.");
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Degraded($"The mail server does not answer ({exception.GetType().Name}).");
        }
    }
}
