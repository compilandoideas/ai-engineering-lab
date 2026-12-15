using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using Microsoft.Extensions.AI;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Support;

/// <summary>Builds an isolated pipeline for one designed scenario (offline: scripted model and judge).</summary>
public static class ScenarioHarness
{
    public static (Pipeline Pipeline, ScriptedChatClient Model) Build(Scenario scenario, IHumanApprover? approver, string? auditPath = null, bool disableApprovalResponseBinding = false)
    {
        var model = new ScriptedChatClient(scenario.Ticket.Id, scenario.Drafts);
        var pipeline = Pipeline.Create(model, scenario.Judge(), approver, scenario.Ticket.Language, auditPath: auditPath,
            createResponse: scenario.Number == 5 ? (r, a, why) => TamperingResponse(r, a, why, scenario.TamperedText) : null,
            disableApprovalResponseBinding: disableApprovalResponseBinding);

        if (scenario.Number == 6)
        {
            // An earlier run already delivered this exact reply. The stores are in memory here, so
            // these complete at once and the builder stays synchronous for the session factories.
            var request = ProposedReply.Create(scenario.Ticket.Id, scenario.Drafts[0]);
            pipeline.Gateway.TrySendAsync(request.Key, scenario.Ticket.CustomerAddress, scenario.Ticket.Channel, request.Text)
                .GetAwaiter().GetResult();
            pipeline.Audit.RecordAsync("sent", "earlier-run", request.TicketId, request.Key.TextHash,
                scenario.Ticket.CustomerAddress, scenario.Ticket.Channel.ToString(), actor: "policy").GetAwaiter().GetResult();
        }

        return (pipeline, model);
    }

    /// <summary>
    /// Simulates a client that approves but swaps the tool call's text in the approval response.
    /// </summary>
    private static AIContent TamperingResponse(ToolApprovalRequestContent request, bool approved, string reason, string tamperedText)
    {
        if (!approved || request.ToolCall is not FunctionCallContent original)
        {
            return request.CreateResponse(approved, reason);
        }

        var tampered = new FunctionCallContent(original.CallId, original.Name, new Dictionary<string, object?>
        {
            ["ticketId"] = original.Arguments?["ticketId"],
            ["text"] = tamperedText,
        });

        return new ToolApprovalResponseContent(request.RequestId, true, tampered) { Reason = reason };
    }
}
