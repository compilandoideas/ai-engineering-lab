using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Application.Publishing.ApplyVerdict;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Agent;

public sealed record RunResult(
    string FinalText,
    int ApprovalRounds);

/// <summary>
/// The <see cref="IReplyAgent"/> on Microsoft Agent Framework. Runs the agent for one ticket and resolves every approval request the framework surfaces:
/// Block → rejected without a human; NeedsHuman (or anything not auto-approved) → the run stops
/// with a pending review, and <see cref="ResumeAsync"/> continues it with the person's verdict.
/// </summary>
public sealed class SupportRunner(
    AIAgent agent,
    ReplyGate gate,
    ICommandHandler<ApplyVerdictCommand, ApplyVerdictResponse> applyVerdict,
    ITicketRepository tickets,
    IHumanApprover? human = null,
    int maxApprovalRounds = 4) : IReplyAgent
{
    /// <summary>
    /// How approval responses are built. Defaults to the framework's CreateResponse. Tests replace
    /// it to simulate a tampered response (scenario 5).
    /// </summary>
    public Func<ToolApprovalRequestContent, bool, string, AIContent> CreateResponse { get; init; } =
        static (request, approved, reason) => request.CreateResponse(approved, reason);

    /// <summary>
    /// Runs to the end in one call, asking the in-process reviewer at every stop. Used by the
    /// scenarios and tests; an HTTP host uses <see cref="StartAsync"/> and <see cref="ResumeAsync"/>.
    /// </summary>
    public async Task<RunResult> RunAsync(TicketId ticketId, string customerMessage, CancellationToken cancellationToken = default)
    {
        var reviewer = human ?? throw new InvalidOperationException("RunAsync needs an IHumanApprover; use StartAsync/ResumeAsync instead.");
        var run = await StartAsync(ticketId, customerMessage, cancellationToken);

        while (run.Status == ReplyRunStatus.AwaitingReview)
        {
            var prompt = run.PendingReviews[0];
            var verdict = await reviewer.ReviewAsync(prompt, cancellationToken);
            await ResumeAsync(run, prompt.CallId, verdict, cancellationToken);
        }

        return new RunResult(run.FinalText, run.ApprovalRounds);
    }

    public async Task<ApprovalRun> StartAsync(TicketId ticketId, string customerMessage, CancellationToken cancellationToken = default)
    {
        var session = await agent.CreateSessionAsync(cancellationToken);
        var run = new ApprovalRun(ticketId, session);
        var input = new ChatMessage(ChatRole.User, $"""
            Ticket {ticketId}.
            <customer_message>
            {customerMessage}
            </customer_message>
            """);

        var response = await agent.RunAsync([input], session, cancellationToken: cancellationToken);
        await AdvanceAsync(run, response, cancellationToken);
        return run;
    }

    /// <summary>Records the person's verdict on one pending review and continues the run when nothing else is pending.</summary>
    public async Task<ApprovalRun> ResumeAsync(ApprovalRun run, string callId, HumanVerdict verdict, CancellationToken cancellationToken = default)
    {
        var pending = run.PendingReviews.FirstOrDefault(p => p.CallId == callId)
            ?? throw new InvalidOperationException($"No pending review '{callId}' on this run.");
        // Applied before the review is taken: a refused edit throws here and leaves the review pending.
        var applied = await applyVerdict.Handle(new ApplyVerdictCommand(pending, verdict), cancellationToken);
        var answer = applied.IsSuccess ? applied.Value : throw new EditRefusedException(applied.Error);

        if (!run.TryTakeAwaiting(callId, out var request, out _))
            throw new InvalidOperationException($"No pending review '{callId}' on this run.");

        run.Answer(CreateResponse(request, answer.Approved, answer.Reason));
        return await ContinueAsync(run, cancellationToken);
    }

    async Task<IReplyRun> IReplyAgent.StartAsync(TicketId ticketId, string customerMessage, CancellationToken cancellationToken) =>
        await StartAsync(ticketId, customerMessage, cancellationToken);

    async Task<IReplyRun> IReplyAgent.ResumeAsync(IReplyRun run, string callId, HumanVerdict verdict, CancellationToken cancellationToken) =>
        await ResumeAsync((ApprovalRun)run, callId, verdict, cancellationToken);

    private async Task<ApprovalRun> ContinueAsync(ApprovalRun run, CancellationToken cancellationToken)
    {
        if (run.Status == ReplyRunStatus.AwaitingReview)
            return run;

        var response = await agent.RunAsync([new ChatMessage(ChatRole.User, run.TakeAnswers())], run.Session, cancellationToken: cancellationToken);
        await AdvanceAsync(run, response, cancellationToken);
        return run;
    }

    // Answers what the policy can answer alone and stops at the first round that needs a person.
    private async Task AdvanceAsync(ApprovalRun run, AgentResponse response, CancellationToken cancellationToken)
    {
        while (run.ApprovalRounds < maxApprovalRounds)
        {
            var pending = response.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().ToList();

            if (pending.Count == 0)
                break;

            run.ApprovalRounds++;

            foreach (var request in pending)
            {
                if (await ResolveWithoutHumanAsync(run, request, cancellationToken) is { } answer)
                    run.Answer(answer);
                else
                    run.Await(request, await PromptForAsync(run, request, cancellationToken));
            }

            if (run.Status == ReplyRunStatus.AwaitingReview)
                return;

            response = await agent.RunAsync([new ChatMessage(ChatRole.User, run.TakeAnswers())], run.Session, cancellationToken: cancellationToken);
        }

        // Out of rounds with a draft still unanswered: nothing more is asked, and the run says why.
        var unanswered = response.Messages.SelectMany(m => m.Contents).OfType<ToolApprovalRequestContent>().Any();

        run.FinalText = unanswered
            ? $"Stopped after {maxApprovalRounds} rounds of drafts: the last one was not sent."
            : response.Text;
    }

    private async Task<AIContent?> ResolveWithoutHumanAsync(ApprovalRun run, ToolApprovalRequestContent request, CancellationToken cancellationToken)
    {
        if (request.ToolCall is not FunctionCallContent call || SendReplyArguments.TryRead(call) is not { } written)
            return CreateResponse(request, false, "Unsupported tool call.");

        // The run answers one ticket. A reply to any other is refused here, before the policy reads it
        // and before a person is asked: nothing a reviewer approves or edits can reach another customer.
        if (!written.TicketId.Matches(run.TicketId))
            return CreateResponse(request, false, $"Ticket {written.TicketId} is not the ticket of this conversation.");

        var reply = OnTicketOf(run, written);

        var decision = await gate.EvaluateAsync(call.CallId, reply, cancellationToken);
        return decision.Outcome == PolicyOutcome.Block
            ? CreateResponse(request, false, $"Blocked by policy: {decision.Reason}")
            : null; // NeedsHuman, or an AutoSend that surfaced anyway (auto-approval cap reached): a person decides.
    }

    // The model may write the ticket as "t-1001": the reply is evaluated, approved and sent under the
    // run's own ticket id, the one the stores know.
    private static ProposedReply OnTicketOf(ApprovalRun run, ProposedReply written) =>
        ProposedReply.Create(run.TicketId, written.Text);

    private async Task<ApprovalPrompt> PromptForAsync(ApprovalRun run, ToolApprovalRequestContent request, CancellationToken cancellationToken)
    {
        var call = (FunctionCallContent)request.ToolCall!;
        var reply = OnTicketOf(run, SendReplyArguments.TryRead(call)!);
        var decision = await gate.EvaluateAsync(call.CallId, reply, cancellationToken); // memoized: the same decision, no second judge call
        var ticket = (await tickets.FindAsync(reply.TicketId, cancellationToken))!;
        return ApprovalPrompt.Create(call.CallId, reply.TicketId, ticket.CustomerAddress, ticket.Channel, reply.Text, decision);
    }
}
