using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Replies.Infrastructure.Runs;

/// <summary>
/// On start, closes the runs an earlier process left open
/// (<see cref="DependencyInjection.CloseInterruptedRunsAsync"/>). A hosted service, so it runs after
/// the event bus has started and before the API takes its first request.
/// </summary>
internal sealed partial class InterruptedRuns(IServiceProvider services, ILogger<InterruptedRuns> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var closed = await services.CloseInterruptedRunsAsync(cancellationToken);

        if (closed > 0)
            LogClosed(closed);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Closed {Count} run(s) an earlier process left open")]
    private partial void LogClosed(int count);
}
