using HitlSendReply.Common.Application;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// A delivery leaves the module as an integration event: saving the run dispatches ReplySent, its
/// domain event handler publishes ReplySentIntegrationEvent, and Wolverine hands it to a handler in
/// another assembly, as another module's Presentation would. Without a database: Wolverine in memory.
/// </summary>
public class IntegrationEventTests
{
    [Fact]
    public async Task A_sent_reply_reaches_another_module_as_an_integration_event()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Services.AddSingleton<ReceivedReplies>();
        builder.Services.AddApplication([Application.AssemblyReference.Assembly]);
        builder.Services.AddInfrastructure([typeof(IntegrationEventTests).Assembly]);
        builder.Services.AddRepliesModule(new ConfigurationBuilder().Build());
        using var host = builder.Build();
        await host.StartAsync();

        var run = Run.Start(new RunId("run-1"), new TicketId("T-1002"), "hi", RunMode.Scenario, subject: "Package arrived damaged", senderIsCustomer: true, language: Language.Es);
        var text = "Your order shipped on November 12.";
        var key = ReplyKey.For(new TicketId("T-1002"), text);
        run.Advance(awaitingReview: false, [], "Done.",
            [SentReply.Create(key, "li.wang@example.com", Channel.Email, text, DateTimeOffset.UtcNow)]);
        var raised = Assert.IsType<ReplySentDomainEvent>(Assert.Single(run.DomainEvents));

        await host.Services.GetRequiredService<IRunRepository>().AddAsync(run);

        Assert.Empty(run.DomainEvents);
        var published = await host.Services.GetRequiredService<ReceivedReplies>().WaitForAsync("run-1");
        Assert.NotNull(published);
        Assert.Equal(raised.Id, published.Id);
        Assert.Equal(("T-1002", key.TextHash, "li.wang@example.com", "Email", "Re: Package arrived damaged", text, "es"),
            (published.TicketId, published.TextHash, published.Recipient, published.Channel, published.Subject, published.Text, published.Language));
        await host.StopAsync();
    }
}
