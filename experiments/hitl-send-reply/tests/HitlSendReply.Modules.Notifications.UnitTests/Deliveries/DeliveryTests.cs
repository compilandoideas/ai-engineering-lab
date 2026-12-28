using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Xunit;

namespace HitlSendReply.Modules.Notifications.UnitTests.Deliveries;

public class DeliveryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    internal static Delivery Queued() =>
        Delivery.Queue(DeliveryId.New(), "run-1", "T-1001", "hash-1", "ana.perez@example.com", "Re: Order", "Your order shipped.", "en", Now);

    [Theory]
    [InlineData("es", "es")]
    [InlineData(" ES ", "es")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    public void A_delivery_keeps_the_language_as_a_lowercase_code_english_when_missing(string? language, string expected) =>
        Assert.Equal(expected, Delivery.Queue(DeliveryId.New(), "run-1", "T-1001", "hash-1", "ana.perez@example.com", "Re: Order", "Hi.", language, Now).Language);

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
        delivery.Claim(Now);

        Assert.True(delivery.MarkDelivered(Now).IsSuccess);

        Assert.Equal((DeliveryStatus.Delivered, 1, Now), (delivery.Status, delivery.Attempts, delivery.DeliveredAt));
        Assert.Null(delivery.ClaimedAt);
        var raised = Assert.IsType<DeliveryDeliveredDomainEvent>(Assert.Single(delivery.DomainEvents));
        Assert.Equal((delivery.Id, "run-1", "T-1001", "hash-1"), (raised.DeliveryId, raised.RunId, raised.TicketId, raised.TextHash));
    }

    [Fact]
    public void A_failed_attempt_keeps_it_queued_until_the_last_one()
    {
        var delivery = Queued();

        for (var attempt = 1; attempt < Delivery.MaxAttempts; attempt++)
        {
            delivery.Claim(Now);
            delivery.RecordFailure($"refused {attempt}");
            Assert.Equal((DeliveryStatus.Queued, attempt), (delivery.Status, delivery.Attempts));
            Assert.Empty(delivery.DomainEvents);
        }

        delivery.Claim(Now);
        delivery.RecordFailure("refused again");

        Assert.Equal((DeliveryStatus.Failed, Delivery.MaxAttempts, "refused again"), (delivery.Status, delivery.Attempts, delivery.LastError));
        Assert.Equal("refused again", Assert.IsType<DeliveryFailedDomainEvent>(Assert.Single(delivery.DomainEvents)).Error);
    }

    [Fact]
    public void A_delivery_that_succeeds_after_failing_clears_the_error()
    {
        var delivery = Queued();
        delivery.Claim(Now);
        delivery.RecordFailure("timeout");

        delivery.Claim(Now);
        delivery.MarkDelivered(Now);

        Assert.Equal((DeliveryStatus.Delivered, 2, null), (delivery.Status, delivery.Attempts, delivery.LastError));
    }

    [Fact]
    public void A_decided_delivery_cannot_change()
    {
        var delivered = Queued();
        delivered.Claim(Now);
        delivered.MarkDelivered(Now);
        delivered.ClearDomainEvents();

        Assert.Equal("Deliveries.NotQueued", delivered.Claim(Now).Error.Code);
        Assert.Equal("Deliveries.NotClaimed", delivered.MarkDelivered(Now).Error.Code);
        Assert.Equal("Deliveries.NotClaimed", delivered.RecordFailure("late").Error.Code);
        Assert.Equal((DeliveryStatus.Delivered, 1), (delivered.Status, delivered.Attempts));
        Assert.Empty(delivered.DomainEvents);
    }

    [Fact]
    public void An_outcome_needs_a_claim_first()
    {
        var delivery = Queued();

        Assert.Equal("Deliveries.NotClaimed", delivery.MarkDelivered(Now).Error.Code);
        Assert.Equal("Deliveries.NotClaimed", delivery.RecordFailure("refused").Error.Code);
        Assert.Equal((DeliveryStatus.Queued, 0), (delivery.Status, delivery.Attempts));
    }

    [Fact]
    public void While_one_attempt_has_it_another_cannot_claim_it()
    {
        var delivery = Queued();
        delivery.Claim(Now);

        var second = delivery.Claim(Now + Delivery.ClaimTimeout - TimeSpan.FromSeconds(1));

        Assert.Equal("Deliveries.NotQueued", second.Error.Code);
        Assert.Equal((DeliveryStatus.Sending, 1, Now), (delivery.Status, delivery.Attempts, delivery.ClaimedAt));
    }

    [Fact]
    public void A_claim_that_never_came_back_is_taken_over_once_it_is_old_enough()
    {
        var delivery = Queued();
        delivery.Claim(Now);
        var later = Now + Delivery.ClaimTimeout;

        Assert.True(delivery.IsAbandoned(later));
        Assert.True(delivery.Claim(later).IsSuccess);

        Assert.Equal((DeliveryStatus.Sending, 2, later), (delivery.Status, delivery.Attempts, delivery.ClaimedAt));
    }

    [Fact]
    public void An_abandoned_last_attempt_is_given_up_instead_of_sent_again()
    {
        var delivery = Queued();
        var at = Now;

        for (var attempt = 1; attempt <= Delivery.MaxAttempts; attempt++)
        {
            Assert.True(delivery.Claim(at).IsSuccess);
            at += Delivery.ClaimTimeout;
        }

        Assert.True(delivery.Claim(at).IsFailure);

        Assert.Equal((DeliveryStatus.Failed, Delivery.MaxAttempts), (delivery.Status, delivery.Attempts));
        Assert.IsType<DeliveryFailedDomainEvent>(Assert.Single(delivery.DomainEvents));
    }
}
