using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>
/// One agent run on one ticket, from an inbound email until nothing is left to review. It knows what
/// waits for a person, what reached the customer and what people decided, and raises an event for
/// each reply sent, approved or rejected. The agent does the drafting; the run records the outcome.
/// </summary>
public sealed class Run : AggregateRoot<string>
{
    private Run(string id, string ticketId, string customerMessage)
        : base(id)
    {
        TicketId = ticketId;
        CustomerMessage = customerMessage;
    }

    public string TicketId { get; }

    public string CustomerMessage { get; }

    public RunStatus Status { get; private set; } = RunStatus.Starting;

    /// <summary>Why the run could not start, when Status is Failed.</summary>
    public string? Error { get; private set; }

    /// <summary>What a person must decide before the run can continue.</summary>
    public IReadOnlyList<ApprovalPrompt> PendingReviews { get; private set; } = [];

    /// <summary>What reached the customer, in order.</summary>
    public IReadOnlyList<SentReply> Sent { get; private set; } = [];

    /// <summary>The agent's last message to the operator (not the reply to the customer).</summary>
    public string FinalText { get; private set; } = "";

    public static Run Start(string id, string ticketId, string customerMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ticketId);

        return new Run(id, ticketId, customerMessage ?? "");
    }

    public void Fail(string error)
    {
        Status = RunStatus.Failed;
        Error = error;
    }

    /// <summary>Records where the agent stopped: still waiting for people, or done. Each new delivery raises ReplySent.</summary>
    public void Advance(bool awaitingReview, IReadOnlyList<ApprovalPrompt> pendingReviews, string finalText, IReadOnlyCollection<SentReply> sent)
    {
        foreach (var reply in sent.Where(s => Sent.All(known => known.Key != s.Key)))
        {
            RaiseDomainEvent(new ReplySentDomainEvent(Id, reply.Key.TicketId, reply.Key.TextHash, reply.Recipient, reply.Channel.ToString()));
        }

        Status = awaitingReview ? RunStatus.AwaitingReview : RunStatus.Completed;
        PendingReviews = [.. pendingReviews];
        FinalText = finalText;
        Sent = [.. sent];
    }

    /// <summary>A review can be taken only once the run has started, and only on a review that is pending.</summary>
    public Result CanReview(string callId)
    {
        if (Status is RunStatus.Starting or RunStatus.Failed)
        {
            return Result.Failure(RunErrors.Starting(Error));
        }

        return PendingReviews.Any(p => p.CallId == callId)
            ? Result.Success()
            : Result.Failure(RunErrors.NoPendingReview(callId));
    }

    /// <summary>Records a person's verdict on a pending review. Call it before <see cref="Advance"/> takes the review away.</summary>
    public void RecordVerdict(string callId, HumanVerdict verdict)
    {
        var prompt = PendingReviews.FirstOrDefault(p => p.CallId == callId)
            ?? throw new InvalidOperationException($"No pending review '{callId}' on run '{Id}'.");

        if (verdict.Approved)
        {
            var edited = verdict.EditedText is { } text && text != prompt.Text;
            RaiseDomainEvent(new ReplyApprovedDomainEvent(Id, callId, prompt.TicketId, verdict.Reviewer, edited));
        }
        else
        {
            RaiseDomainEvent(new ReplyRejectedDomainEvent(Id, callId, prompt.TicketId, verdict.Reviewer, verdict.Reason));
        }
    }
}
