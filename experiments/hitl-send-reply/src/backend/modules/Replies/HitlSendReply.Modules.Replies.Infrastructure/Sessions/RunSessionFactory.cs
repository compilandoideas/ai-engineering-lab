using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Infrastructure.Sessions;

/// <summary>
/// With a model configured the real agent and judge answer. Without one, the designed case for that
/// ticket plays the agent (scripted drafts and judge), so the demo works with no key.
/// </summary>
public sealed class RunSessionFactory(LiveModels live, IServiceScopeFactory? scopes = null) : IRunSessionFactory
{
    public RunSession Create(Ticket ticket)
    {
        if (live.IsConfigured)
        {
            var usage = live.NewMeter();

            return Pipeline.Create(live.AgentFor(usage), live.CreateJudge(usage), human: null, ticket.Language, scopes: scopes, ticketId: ticket.Id)
                .Session(RunMode.Live, usage: usage, provenance: live.Provenance);
        }

        var demo = DemoReplies.For(ticket);
        return Pipeline.Create(new ScriptedChatClient(ticket.Id.Value, demo.Drafts), demo.Judge(), human: null, ticket.Language, scopes: scopes, ticketId: ticket.Id)
            .Session(RunMode.Scenario, demo.Case);
    }
}
