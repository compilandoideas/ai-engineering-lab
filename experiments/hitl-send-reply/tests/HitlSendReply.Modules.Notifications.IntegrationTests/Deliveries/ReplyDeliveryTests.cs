using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using HitlSendReply.Modules.Notifications.IntegrationTests.Support;
using HitlSendReply.Modules.Replies.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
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

    private async Task<bool> SettledAsync(string runId) =>
        (await DeliveriesOfAsync(runId)) is [{ Status: not DeliveryStatus.Queued }];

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
    public async Task A_reply_on_another_channel_is_not_emailed()
    {
        var runId = Guid.NewGuid().ToString("n");

        await host.PublishAsync(ReplySent(runId, channel: "Chat"));
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.Empty(await DeliveriesOfAsync(runId));
        Assert.Empty(host.MailServer.TakenFor(runId));
    }
}
