using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Xunit;

namespace HitlSendReply.Modules.Notifications.UnitTests.Deliveries;

public class DeliveryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    internal static Delivery Queued() =>
        Delivery.Queue(Guid.NewGuid(), "run-1", "T-1001", "hash-1", "ana.perez@example.com", "Re: Order", "Your order shipped.", "en", Now);

    [Theory]
    [InlineData("es", "es")]
    [InlineData(" ES ", "es")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    public void A_delivery_keeps_the_language_as_a_lowercase_code_english_when_missing(string? language, string expected) =>
        Assert.Equal(expected, Delivery.Queue(Guid.NewGuid(), "run-1", "T-1001", "hash-1", "ana.perez@example.com", "Re: Order", "Hi.", language, Now).Language);

    [Fact]
    public void A_queued_delivery_has_not_been_tried()
    {
        var delivery = Queued();

        Assert.Equal((DeliveryStatus.Queued, 0, null), (delivery.Status, delivery.Attempts, delivery.LastError));
        Assert.Empty(delivery.DomainEvents);
    }

    [Fact]
    public void Delivering_counts_the_attempt_and_raises_delivered()
    {
        var delivery = Queued();

        Assert.True(delivery.MarkDelivered(Now).IsSuccess);

        Assert.Equal((DeliveryStatus.Delivered, 1, Now), (delivery.Status, delivery.Attempts, delivery.DeliveredAt));
        var raised = Assert.IsType<DeliveryDeliveredDomainEvent>(Assert.Single(delivery.DomainEvents));
        Assert.Equal((delivery.Id, "run-1", "T-1001", "hash-1"), (raised.DeliveryId, raised.RunId, raised.TicketId, raised.TextHash));
    }

    [Fact]
    public void A_failed_attempt_keeps_it_queued_until_the_last_one()
    {
        var delivery = Queued();

        for (var attempt = 1; attempt < Delivery.MaxAttempts; attempt++)
        {
            delivery.RecordFailure($"refused {attempt}");
            Assert.Equal((DeliveryStatus.Queued, attempt), (delivery.Status, delivery.Attempts));
            Assert.Empty(delivery.DomainEvents);
        }

        delivery.RecordFailure("refused again");

        Assert.Equal((DeliveryStatus.Failed, Delivery.MaxAttempts, "refused again"), (delivery.Status, delivery.Attempts, delivery.LastError));
        Assert.Equal("refused again", Assert.IsType<DeliveryFailedDomainEvent>(Assert.Single(delivery.DomainEvents)).Error);
    }

    [Fact]
    public void A_delivery_that_succeeds_after_failing_clears_the_error()
    {
        var delivery = Queued();
        delivery.RecordFailure("timeout");

        delivery.MarkDelivered(Now);

        Assert.Equal((DeliveryStatus.Delivered, 2, null), (delivery.Status, delivery.Attempts, delivery.LastError));
    }

    [Fact]
    public void A_decided_delivery_cannot_change()
    {
        var delivered = Queued();
        delivered.MarkDelivered(Now);
        delivered.ClearDomainEvents();

        Assert.Equal("Deliveries.NotQueued", delivered.MarkDelivered(Now).Error.Code);
        Assert.Equal("Deliveries.NotQueued", delivered.RecordFailure("late").Error.Code);
        Assert.Equal((DeliveryStatus.Delivered, 1), (delivered.Status, delivered.Attempts));
        Assert.Empty(delivered.DomainEvents);
    }
}
