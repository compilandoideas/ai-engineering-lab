using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Modules.Notifications.Infrastructure.Recovery;

/// <summary>
/// Picks up the deliveries whose attempt never came back: the process died between claiming one and
/// saving what the mail server said. Nothing else would try them again, so every minute those whose
/// claim is older than <see cref="Delivery.ClaimTimeout"/> get another attempt. Whether the dead
/// attempt reached the mail server is unknown, so that email may arrive twice, with the same
/// Message-ID. The other choice is an email that may never arrive.
/// </summary>
internal sealed partial class AbandonedDeliveries(
    IDeliveryRepository deliveries,
    IServiceScopeFactory scopes,
    TimeProvider time,
    ILogger<AbandonedDeliveries> logger)
    : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Every, time);

        do
        {
            try
            {
                await RetryAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailed(exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>One pass: another attempt for each abandoned delivery. Returns how many it tried.</summary>
    internal async Task<int> RetryAsync(CancellationToken cancellationToken)
    {
        var abandoned = await deliveries.ListClaimedBeforeAsync(time.GetUtcNow() - Delivery.ClaimTimeout, cancellationToken);

        foreach (var delivery in abandoned)
        {
            await using var scope = scopes.CreateAsyncScope();
            var send = scope.ServiceProvider.GetRequiredService<ICommandHandler<SendDeliveryCommand, DeliveryStatus>>();
            var sent = await send.Handle(new SendDeliveryCommand(delivery.Id), cancellationToken);

            LogRetried(delivery.Id.Value, sent.IsSuccess ? sent.Value.ToString() : sent.Error.Code);
        }

        return abandoned.Count;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Delivery {DeliveryId} was left while sending; tried again: {Outcome}")]
    private partial void LogRetried(Guid deliveryId, string outcome);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not retry the abandoned deliveries")]
    private partial void LogFailed(Exception exception);
}
