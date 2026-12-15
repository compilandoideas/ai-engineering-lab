using HitlSendReply.Common.Application;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationEvents;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// A delivery leaves the module as an integration event: the run raises ReplySent, its domain event
/// handler publishes ReplySentIntegrationEvent, and the bus hands it to a handler in another assembly,
/// as another module's Presentation would.
/// </summary>
public class IntegrationEventTests
{
    [Fact]
    public async Task A_sent_reply_reaches_another_module_as_an_integration_event()
    {
        var received = new ReceivedReplies();
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(received);
        services.AddApplication([Application.AssemblyReference.Assembly]);
        services.AddInfrastructure([typeof(IntegrationEventTests).Assembly]);
        await using var provider = services.BuildServiceProvider();

        var run = Run.Start("run-1", "T-1002", "hi", RunMode.Scenario);
        var key = ReplyKey.For("T-1002", "Your order shipped on November 12.");
        run.Advance(awaitingReview: false, [], "Done.",
            [SentReply.Create(key, "li.wang@example.com", Channel.Email, "Your order shipped on November 12.", DateTimeOffset.UtcNow)]);
        var raised = Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents));

        await provider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(run);

        var published = Assert.Single(received.Events);
        Assert.Equal(raised.Id, published.Id);
        Assert.Equal(("run-1", "T-1002", "li.wang@example.com", "Email", key.TextHash),
            (published.RunId, published.TicketId, published.Recipient, published.Channel, published.TextHash));
    }

    internal sealed class ReceivedReplies
    {
        public List<ReplySentIntegrationEvent> Events { get; } = [];
    }

    internal sealed class RecordReplySent(ReceivedReplies received) : IntegrationEventHandler<ReplySentIntegrationEvent>
    {
        public override Task Handle(ReplySentIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        {
            received.Events.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }
}
