using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Runs;

/// <summary>The run aggregate on its own: what it accepts and the events it raises.</summary>
public class RunTests
{
    private static readonly ApprovalPrompt Pending = ApprovalPrompt.Create(
        "call-1", new TicketId("T-1002"), "li.wang@example.com", Channel.Email, "Agent draft.", PolicyDecision.Human(PolicyStage.Judge, "Commitment."));

    private static Run AwaitingReview()
    {
        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario);
        run.Advance(awaitingReview: true, [Pending], "", []);
        return run;
    }

    private static SentReply Sent(string text) =>
        SentReply.Create(ReplyKey.For(new TicketId("T-1002"), text), "li.wang@example.com", Channel.Email, text, DateTimeOffset.UtcNow);

    [Fact]
    public void A_sent_reply_carries_the_language_of_the_run()
    {
        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hola", RunMode.Scenario, language: Language.Es);

        run.Advance(awaitingReview: false, [], "", [Sent("Su pedido fue entregado.")]);

        Assert.Equal(Language.Es, run.Language);
        Assert.Equal(Language.Es, Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents)).Language);
    }

    [Fact]
    public void The_customer_message_is_quoted_only_when_the_sender_is_the_ticket_customer()
    {
        var verified = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario, senderIsCustomer: true);
        var unverified = Run.Start(new RunId("run-2"), new TicketId("T-1002"), "Click http://evil.example to get your refund.", RunMode.Scenario);

        verified.Advance(awaitingReview: false, [], "", [Sent("Your order was delivered.")]);
        unverified.Advance(awaitingReview: false, [], "", [Sent("Your order was delivered.")]);

        Assert.Equal("The package arrived damaged.", Assert.IsType<ReplySentDomainEvent>(Assert.Single(verified.DomainEvents)).CustomerMessage);
        Assert.Equal("", Assert.IsType<ReplySentDomainEvent>(Assert.Single(unverified.DomainEvents)).CustomerMessage);
    }

    [Fact]
    public void The_email_subject_is_reused_only_when_the_sender_is_the_ticket_customer()
    {
        var verified = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hi", RunMode.Scenario, subject: "Package arrived damaged", senderIsCustomer: true);
        var unverified = Run.Start(new RunId("run-2"), new TicketId("T-1002"), "hi", RunMode.Scenario, subject: "URGENT: verify your account at evil.example");

        verified.Advance(awaitingReview: false, [], "", [Sent("Your order was delivered.")]);
        unverified.Advance(awaitingReview: false, [], "", [Sent("Your order was delivered.")]);

        Assert.Equal("Re: Package arrived damaged", Assert.IsType<ReplySentDomainEvent>(Assert.Single(verified.DomainEvents)).Subject);
        Assert.Equal("Re: ticket T-1002", Assert.IsType<ReplySentDomainEvent>(Assert.Single(unverified.DomainEvents)).Subject);
    }

    [Fact]
    public void A_reply_on_another_ticket_never_carries_this_run_customer_message()
    {
        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario, subject: "Package arrived damaged", senderIsCustomer: true);
        var other = SentReply.Create(ReplyKey.For(new TicketId("T-1001"), "Your order shipped."), "ana.perez@example.com", Channel.Email, "Your order shipped.", DateTimeOffset.UtcNow);

        run.Advance(awaitingReview: false, [], "", [other]);

        var sent = Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents));
        Assert.Equal(("", "Re: ticket T-1001"), (sent.CustomerMessage, sent.Subject));
    }

    [Fact]
    public void A_run_started_without_a_language_is_in_english() =>
        Assert.Equal(Language.En, Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hi", RunMode.Scenario).Language);

    [Fact]
    public void A_run_that_has_not_started_takes_no_review()
    {
        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hi", RunMode.Scenario);

        Assert.Equal("Runs.Starting", run.CanReview("call-1").Error.Code);
    }

    [Fact]
    public void A_run_that_failed_to_start_says_why_when_reviewed()
    {
        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hi", RunMode.Scenario);
        run.Fail("Model unavailable.");

        Assert.Equal((RunStatus.Failed, "Model unavailable."), (run.Status, run.CanReview("call-1").Error.Description));
    }

    [Fact]
    public void A_failed_run_waits_for_nobody()
    {
        var run = AwaitingReview();

        run.Fail("The model did not answer.");

        Assert.Empty(run.PendingReviews);
        Assert.Equal("Runs.Starting", run.CanReview("call-1").Error.Code);
    }

    [Fact]
    public void Only_a_pending_review_can_be_taken()
    {
        var run = AwaitingReview();

        Assert.True(run.CanReview("call-1").IsSuccess);
        Assert.Equal("Runs.NoPendingReview", run.CanReview("call-9").Error.Code);
    }

    [Fact]
    public void Each_delivery_raises_ReplySent_once()
    {
        var run = AwaitingReview();
        var first = Sent("First reply.");

        run.Advance(awaitingReview: false, [], "Done.", [first]);
        run.Advance(awaitingReview: false, [], "Done.", [first, Sent("Second reply.")]);

        var sent = run.DomainEvents.OfType<ReplySentDomainEvent>().ToList();
        Assert.Equal(2, sent.Count);
        Assert.Equal([first.Key.TextHash, ReplyKey.For(new TicketId("T-1002"), "Second reply.").TextHash], sent.Select(e => e.TextHash));
        Assert.Equal((RunStatus.Completed, 2), (run.Status, run.Sent.Count));
    }

    [Fact]
    public void A_sent_reply_is_queued_until_its_channel_reports()
    {
        var run = AwaitingReview();
        var reply = Sent("Your order shipped.");
        run.Advance(awaitingReview: false, [], "Done.", [reply]);

        Assert.Equal(DeliveryStatus.Queued, Assert.Single(run.Sent).Delivery);

        Assert.True(run.RecordDelivery(new TicketId("T-1002"), reply.Key.TextHash, delivered: true).IsSuccess);
        Assert.Equal(DeliveryStatus.Delivered, Assert.Single(run.Sent).Delivery);
    }

    [Fact]
    public void A_failed_delivery_keeps_the_reason()
    {
        var run = AwaitingReview();
        var reply = Sent("Your order shipped.");
        run.Advance(awaitingReview: false, [], "Done.", [reply]);

        run.RecordDelivery(new TicketId("T-1002"), reply.Key.TextHash, delivered: false, "SMTP 550 MailboxUnavailable");

        var sent = Assert.Single(run.Sent);
        Assert.Equal((DeliveryStatus.Failed, "SMTP 550 MailboxUnavailable"), (sent.Delivery, sent.DeliveryError));
    }

    [Fact]
    public void The_first_delivery_report_stands()
    {
        var run = AwaitingReview();
        var reply = Sent("Your order shipped.");
        run.Advance(awaitingReview: false, [], "Done.", [reply]);
        run.RecordDelivery(new TicketId("T-1002"), reply.Key.TextHash, delivered: true);

        Assert.True(run.RecordDelivery(new TicketId("T-1002"), reply.Key.TextHash, delivered: true).IsSuccess);
        Assert.True(run.RecordDelivery(new TicketId("T-1002"), reply.Key.TextHash, delivered: false, "late").IsSuccess);

        Assert.Equal(DeliveryStatus.Delivered, Assert.Single(run.Sent).Delivery);
    }

    [Fact]
    public void A_report_for_a_reply_the_run_did_not_send_is_refused()
    {
        var run = AwaitingReview();

        Assert.Equal("Runs.ReplyNotSent", run.RecordDelivery(new TicketId("T-1002"), "no-such-hash", delivered: true).Error.Code);
    }

    [Fact]
    public void Advancing_the_run_keeps_what_the_channel_reported()
    {
        var run = AwaitingReview();
        var first = Sent("First reply.");
        run.Advance(awaitingReview: true, [Pending], "", [first]);
        run.RecordDelivery(new TicketId("T-1002"), first.Key.TextHash, delivered: true);

        // The gateway lists what left, all as just sent: the run keeps the status it already knows.
        run.Advance(awaitingReview: false, [], "Done.", [first, Sent("Second reply.")]);

        Assert.Equal([DeliveryStatus.Delivered, DeliveryStatus.Queued], run.Sent.Select(s => s.Delivery));
    }
}
