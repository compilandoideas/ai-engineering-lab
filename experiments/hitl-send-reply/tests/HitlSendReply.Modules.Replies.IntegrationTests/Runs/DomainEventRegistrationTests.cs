using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationTests.Api;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>The host finds a handler for each event the run raises, and the dispatcher reaches it.</summary>
public class DomainEventRegistrationTests
{
    [Fact]
    public async Task Each_run_event_has_a_handler_in_the_host()
    {
        using var factory = new RunsApiTests.ApiFactory();
        using var scope = factory.Services.CreateScope();

        Assert.Single(scope.ServiceProvider.GetServices<IDomainEventHandler<ReplySentDomainEvent>>());
        Assert.Single(scope.ServiceProvider.GetServices<IDomainEventHandler<ReplyApprovedDomainEvent>>());
        Assert.Single(scope.ServiceProvider.GetServices<IDomainEventHandler<ReplyRejectedDomainEvent>>());

        var run = Run.Start("run-1", "T-1002", "hi");
        run.Advance(awaitingReview: true, [ApprovalPrompt.Create("call-1", "T-1002", "li.wang@example.com", Channel.Email, "Draft.",
            PolicyDecision.Human(PolicyStage.Judge, "Commitment."))], "", []);
        run.RecordVerdict("call-1", HumanVerdict.Reject("luis", "Wrong tone."));
        Assert.Single(run.DomainEvents);

        await factory.Services.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(run);
        Assert.Empty(run.DomainEvents);
    }
}
