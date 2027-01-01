using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationTests.Api;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// The host finds the ReplySent handler (it publishes the integration event), and dispatching a run
/// hands its events over and clears them.
/// </summary>
public class DomainEventRegistrationTests
{
    [Fact]
    public async Task The_host_handles_ReplySent_and_dispatching_clears_the_events()
    {
        using var factory = new RunsApiTests.ApiFactory();
        using var scope = factory.Services.CreateScope();

        Assert.Single(scope.ServiceProvider.GetServices<IDomainEventHandler<ReplySentDomainEvent>>());

        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hi", RunMode.Scenario);
        var sent = SentReply.Create(ReplyKey.For(new TicketId("T-1002"), "Reply."), "li.wang@example.com", Channel.Email, "Reply.", DateTimeOffset.UtcNow);
        run.Advance(awaitingReview: false, [], "Done.", [sent]);
        Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents));

        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(run);
        Assert.Empty(run.DomainEvents);
    }
}
