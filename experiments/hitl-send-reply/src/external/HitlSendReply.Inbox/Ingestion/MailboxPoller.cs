using Microsoft.Extensions.Options;

namespace HitlSendReply.Inbox.Ingestion;

/// <summary>The Polling Consumer: every <see cref="IngestionOptions.PollInterval"/>, one pass of <see cref="InboxIngestion"/>.</summary>
public sealed partial class MailboxPoller(IServiceScopeFactory scopes, IOptions<IngestionOptions> options, ILogger<MailboxPoller> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.PollInterval);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var received = await scope.ServiceProvider.GetRequiredService<InboxIngestion>().PollAsync(stoppingToken);
                if (received > 0)
                {
                    LogReceived(received);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Mailpit or the database may still be starting: the next tick tries again.
                LogPollFailed(ex.Message);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Received {Count} new email(s)")]
    private partial void LogReceived(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Inbox not polled: {Error}")]
    private partial void LogPollFailed(string error);
}

/// <summary>The "Inbox" section. Mailpit's API URL comes from the AppHost as Mailpit:ApiUrl.</summary>
public sealed class IngestionOptions
{
    public const string SectionName = "Inbox";

    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);
}
