using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Application.Deliveries.QueueDelivery;
using HitlSendReply.Modules.Notifications.Application.Deliveries.SendDelivery;
using HitlSendReply.Modules.Notifications.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.Infrastructure.Gateway;
using HitlSendReply.Modules.Notifications.Infrastructure.Repositories;
using Xunit;

namespace HitlSendReply.Modules.Notifications.UnitTests.Deliveries;

/// <summary>Queuing is idempotent by reply, and a delivery already decided sends no second email.</summary>
public class DeliveryUseCaseTests
{
    private readonly InMemoryDeliveryRepository _deliveries = new();

    private static QueueDeliveryCommand Reply(string text = "Your order shipped.") =>
        new("run-1", "T-1001", $"hash-{text.Length}", "ana.perez@example.com", "Re: Order", text, "en");

    private Task<Result<DeliveryId>> QueueAsync(QueueDeliveryCommand command) =>
        new QueueDeliveryCommandHandler(_deliveries, TimeProvider.System).Handle(command, CancellationToken.None);

    private Task<Result<DeliveryStatus>> SendAsync(DeliveryId deliveryId, IEmailSender sender) =>
        new SendDeliveryCommandHandler(_deliveries, sender, TimeProvider.System).Handle(new SendDeliveryCommand(deliveryId), CancellationToken.None);

    [Fact]
    public async Task The_same_reply_is_queued_once()
    {
        var first = await QueueAsync(Reply());
        var again = await QueueAsync(Reply());
        var other = await QueueAsync(Reply("A different text."));

        Assert.Equal(first.Value, again.Value);
        Assert.NotEqual(first.Value, other.Value);
    }

    [Fact]
    public async Task A_delivered_reply_is_not_sent_again()
    {
        var sender = new InMemoryEmailSender();
        var id = (await QueueAsync(Reply())).Value;

        Assert.Equal(DeliveryStatus.Delivered, (await SendAsync(id, sender)).Value);
        Assert.Equal(DeliveryStatus.Delivered, (await SendAsync(id, sender)).Value);

        var email = Assert.Single(sender.Sent);
        Assert.Equal(("ana.perez@example.com", "Re: Order", "Your order shipped."), (email.Recipient, email.Subject, email.Body));
    }

    [Fact]
    public async Task A_failed_attempt_is_a_failure_until_the_delivery_gives_up()
    {
        var sender = new RefusingSender();
        var id = (await QueueAsync(Reply())).Value;

        for (var attempt = 1; attempt < Delivery.MaxAttempts; attempt++)
        {
            var tried = await SendAsync(id, sender);
            Assert.Equal("Deliveries.NotSent", tried.Error.Code);
        }

        Assert.Equal(DeliveryStatus.Failed, (await SendAsync(id, sender)).Value);
        Assert.Equal(DeliveryStatus.Failed, (await SendAsync(id, sender)).Value);
        Assert.Equal(Delivery.MaxAttempts, sender.Calls);
    }

    [Fact]
    public async Task Sending_an_unknown_delivery_is_not_found()
    {
        var sent = await SendAsync(DeliveryId.New(), new InMemoryEmailSender());

        Assert.Equal("Deliveries.NotFound", sent.Error.Code);
    }

    private sealed class RefusingSender : IEmailSender
    {
        public int Calls { get; private set; }

        public Task<Result> SendAsync(Delivery delivery, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(Result.Failure(DeliveryErrors.MailServer("550 mailbox unavailable")));
        }
    }
}
