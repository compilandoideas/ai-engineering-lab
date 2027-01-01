using MailKit.Net.Smtp;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Gateway;

/// <summary>
/// Whether the mail server takes a connection, for /health: connect, greet, leave. No email is
/// sent. Degraded rather than unhealthy when it does not: replies wait as deliveries and are tried
/// again, so the API can still take work.
/// </summary>
internal sealed class MailServerHealthCheck(IOptions<SmtpOptions> options) : IHealthCheck
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(3);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var smtp = options.Value;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(Patience);

        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(smtp.Host, smtp.Port, smtp.Security, limit.Token);
            await client.DisconnectAsync(quit: true, limit.Token);

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The kind of error only, as the sender does: the server's text may echo details.
            return HealthCheckResult.Degraded($"The mail server does not answer ({exception.GetType().Name}).");
        }
    }
}
