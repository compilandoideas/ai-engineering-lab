using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Application.Deliveries.QueueDelivery;
using HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.Infrastructure.Recovery;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using HitlSendReply.Modules.Notifications.IntegrationTests.Support;
using HitlSendReply.Modules.Replies.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Notifications.IntegrationTests.Deliveries;

/// <summary>
/// A reply sent by Replies reaches the mail server once, through the event bus: delivered and
/// announced, retried and given up when the server refuses it, and never sent twice.
/// </summary>
public sealed class ReplyDeliveryTests(NotificationsHost host) : IClassFixture<NotificationsHost>
{
    private static ReplySentIntegrationEvent ReplySent(string runId, string recipient = "ana.perez@example.com", string channel = "Email", string language = "en") =>
        new(
            Guid.NewGuid(),
            DateTime.UtcNow,
            runId,
            "T-1001",
            "hash-" + runId,
            recipient,
            channel,
            "Re: Where is my order?",
            "Your order shipped on November 12.",
            language);

    private async Task<List<Delivery>> DeliveriesOfAsync(string runId)
    {
        await using var db = await host.Contexts.CreateDbContextAsync();
        return await db.Deliveries.AsNoTracking().Where(d => d.RunId == runId).ToListAsync();
    }

    private async Task<Result<TResponse>> HandleAsync<TCommand, TResponse>(TCommand command)
        where TCommand : ICommand<TResponse>
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>().Handle(command, CancellationToken.None);
    }

    private async Task<bool> SettledAsync(string runId) =>
        (await DeliveriesOfAsync(runId)) is [{ Status: DeliveryStatus.Delivered or DeliveryStatus.Failed }];

    // The typed id changed no column: the table is the one the last migration left.
    [DockerFact]
    public async Task The_model_matches_the_last_migration()
    {
        await using var db = await host.Contexts.CreateDbContextAsync();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [DockerFact]
    public async Task A_sent_reply_is_delivered_by_email_and_announced()
    {
        var runId = Guid.NewGuid().ToString("n");

        await host.PublishAsync(ReplySent(runId));

        Assert.True(await NotificationsHost.EventuallyAsync(() => SettledAsync(runId)));
        var delivery = Assert.Single(await DeliveriesOfAsync(runId));
        Assert.Equal((DeliveryStatus.Delivered, 1), (delivery.Status, delivery.Attempts));
        var email = Assert.Single(host.MailServer.TakenFor(runId));
        Assert.Equal(("ana.perez@example.com", "Re: Where is my order?", "Your order shipped on November 12."), (email.Recipient, email.Subject, email.Body));
        Assert.True(await NotificationsHost.EventuallyAsync(() =>
            Task.FromResult(host.Outcomes.For<EmailDeliveredIntegrationEvent>(e => e.RunId == runId).Count == 1)));
    }

    [DockerFact]
    public async Task A_reply_is_delivered_in_the_language_of_its_ticket()
    {
        var runId = Guid.NewGuid().ToString("n");

        await host.PublishAsync(ReplySent(runId, "lucia.fernandez@example.com", language: "es"));

        Assert.True(await NotificationsHost.EventuallyAsync(() => SettledAsync(runId)));
        Assert.Equal("es", Assert.Single(await DeliveriesOfAsync(runId)).Language);
        Assert.Equal("es", Assert.Single(host.MailServer.TakenFor(runId)).Language);
    }

    [DockerFact]
    public async Task A_refused_email_is_tried_three_times_then_failed()
    {
        var runId = Guid.NewGuid().ToString("n");
        var recipient = $"bounce-{runId}@example.com";

        await host.PublishAsync(ReplySent(runId, recipient));

        Assert.True(await NotificationsHost.EventuallyAsync(() => SettledAsync(runId)));
        var delivery = Assert.Single(await DeliveriesOfAsync(runId));
        Assert.Equal((DeliveryStatus.Failed, Delivery.MaxAttempts), (delivery.Status, delivery.Attempts));
        Assert.Contains("550", delivery.LastError);
        Assert.Equal(Delivery.MaxAttempts, host.MailServer.TriesFor(recipient));
        Assert.True(await NotificationsHost.EventuallyAsync(() =>
            Task.FromResult(host.Outcomes.For<EmailFailedIntegrationEvent>(e => e.RunId == runId).Count == 1)));
    }

    [DockerFact]
    public async Task The_same_reply_delivered_twice_sends_one_email()
    {
        var runId = Guid.NewGuid().ToString("n");
        var reply = ReplySent(runId);

        await host.PublishAsync(reply);
        Assert.True(await NotificationsHost.EventuallyAsync(() => SettledAsync(runId)));
        await host.PublishAsync(reply);
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.Single(await DeliveriesOfAsync(runId));
        Assert.Single(host.MailServer.TakenFor(runId));
    }

    [DockerFact]
    public async Task Two_attempts_at_the_same_moment_send_one_email()
    {
        // The same event handed over twice at once: both attempts find the delivery waiting.
        var runId = Guid.NewGuid().ToString("n");
        var recipient = $"slow-{runId}@example.com";
        var queued = await HandleAsync<QueueDeliveryCommand, DeliveryId>(
            new QueueDeliveryCommand(runId, "T-1001", "hash-" + runId, recipient, "Re: Where is my order?", "Your order shipped on November 12.", "en"));

        var attempts = await Task.WhenAll(
            Task.Run(() => HandleAsync<SendDeliveryCommand, DeliveryStatus>(new SendDeliveryCommand(queued.Value))),
            Task.Run(() => HandleAsync<SendDeliveryCommand, DeliveryStatus>(new SendDeliveryCommand(queued.Value))));

        Assert.All(attempts, attempt => Assert.True(attempt.IsSuccess));
        Assert.Equal(1, host.MailServer.TriesFor(recipient));
        var delivery = Assert.Single(await DeliveriesOfAsync(runId));
        Assert.Equal((DeliveryStatus.Delivered, 1), (delivery.Status, delivery.Attempts));
    }

    [DockerFact]
    public async Task A_delivery_another_attempt_is_sending_is_left_alone()
    {
        var (id, recipient, runId) = await ClaimedAsync(DateTimeOffset.UtcNow);

        var attempt = await HandleAsync<SendDeliveryCommand, DeliveryStatus>(new SendDeliveryCommand(id));

        Assert.Equal(DeliveryStatus.Sending, attempt.Value);
        Assert.Equal(0, host.MailServer.TriesFor(recipient));
        Assert.Equal(1, Assert.Single(await DeliveriesOfAsync(runId)).Attempts);
    }

    [DockerFact]
    public async Task A_delivery_left_while_sending_is_tried_again_once_its_claim_is_old()
    {
        // The process died between claiming the delivery and saving what the mail server said.
        var (id, recipient, runId) = await ClaimedAsync(DateTimeOffset.UtcNow - Delivery.ClaimTimeout - TimeSpan.FromSeconds(1));

        var retried = await host.Services.GetRequiredService<AbandonedDeliveries>().RetryAsync(CancellationToken.None);

        Assert.True(retried >= 1);
        Assert.Equal(1, host.MailServer.TriesFor(recipient));
        var delivery = Assert.Single(await DeliveriesOfAsync(runId));
        Assert.Equal((id, DeliveryStatus.Delivered, 2), (delivery.Id, delivery.Status, delivery.Attempts));
        Assert.True(await NotificationsHost.EventuallyAsync(() =>
            Task.FromResult(host.Outcomes.For<EmailDeliveredIntegrationEvent>(e => e.RunId == runId).Count == 1)));
    }

    // A delivery an attempt claimed at that moment and never came back to.
    private async Task<(DeliveryId Id, string Recipient, string RunId)> ClaimedAsync(DateTimeOffset at)
    {
        var runId = Guid.NewGuid().ToString("n");
        var recipient = $"left-{runId}@example.com";
        var deliveries = host.Services.GetRequiredService<IDeliveryRepository>();
        var delivery = Delivery.Queue(DeliveryId.New(), runId, "T-1001", "hash-" + runId, recipient, "Re: Where is my order?", "Your order shipped on November 12.", "en", at);
        delivery.Claim(at);
        await deliveries.AddAsync(delivery);

        return (delivery.Id, recipient, runId);
    }

    [DockerFact]
    public async Task A_reply_on_another_channel_is_not_emailed()
    {
        var runId = Guid.NewGuid().ToString("n");

        await host.PublishAsync(ReplySent(runId, channel: "Chat"));
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.Empty(await DeliveriesOfAsync(runId));
        Assert.Empty(host.MailServer.TakenFor(runId));
    }
}
