using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>
/// One agent run on one ticket, from an inbound email until nothing is left to review. It knows what
/// waits for a person and what reached the customer, and raises an event for each reply sent. The
/// agent does the drafting; the run records the outcome.
/// </summary>
public sealed class Run : AggregateRoot<RunId>
{
    // For EF Core: a run is created through Start and rebuilt from the database.
    private Run()
    {
    }

    public TicketId TicketId { get; private set; }

    public string CustomerMessage { get; private set; } = "";

    /// <summary>
    /// Whether the email that started the run came from the ticket's own address. Only then is the
    /// message quoted under the reply: an email matched by a ticket id in its subject can come from
    /// anyone, and its text must not reach the customer under the support letterhead.
    /// </summary>
    public bool SenderIsCustomer { get; private set; }

    /// <summary>The subject of the email that started the run; empty when no email did.</summary>
    public string Subject { get; private set; } = "";

    /// <summary>
    /// The subject of the replies: "Re: " and the email's subject when the ticket's customer wrote it,
    /// or the ticket otherwise. Like the quote, a subject typed by anyone else does not reach the customer.
    /// </summary>
    public string ReplySubject => SenderIsCustomer && Subject.Length > 0 ? $"Re: {Subject}" : $"Re: ticket {TicketId}";

    /// <summary>Whether a real model drafts (Live) or a designed case plays the agent (Scenario).</summary>
    public RunMode Mode { get; private set; }

    /// <summary>The designed case that plays the agent, when Mode is Scenario.</summary>
    public int? Scenario { get; private set; }

    /// <summary>The language of the ticket: the replies are written, and delivered, in it.</summary>
    public Language Language { get; private set; } = Language.En;

    public RunStatus Status { get; private set; } = RunStatus.Starting;

    /// <summary>Why the run could not start, when Status is Failed.</summary>
    public string? Error { get; private set; }

    /// <summary>What a person must decide before the run can continue.</summary>
    public IReadOnlyList<ApprovalPrompt> PendingReviews { get; private set; } = [];

    /// <summary>What reached the customer, in order.</summary>
    public IReadOnlyList<SentReply> Sent { get; private set; } = [];

    /// <summary>The agent's last message to the operator (not the reply to the customer).</summary>
    public string FinalText { get; private set; } = "";

    /// <summary>Calls to the models in this run, agent and judge together.</summary>
    public int ModelCalls { get; private set; }

    public long InputTokens { get; private set; }

    public long OutputTokens { get; private set; }

    /// <summary>Time spent waiting for the models, in milliseconds.</summary>
    public long ModelMilliseconds { get; private set; }

    public ModelUsage Usage => new(ModelCalls, InputTokens, OutputTokens, ModelMilliseconds);

    /// <summary>The model that drafted; empty when a designed case played the agent.</summary>
    public string AgentModel { get; private set; } = "";

    /// <summary>The model that judged; empty when a designed case played the agent.</summary>
    public string JudgeModel { get; private set; } = "";

    /// <summary>The fingerprint of the instructions the agent and the judge were given.</summary>
    public string PromptVersion { get; private set; } = "";

    public RunProvenance Provenance => new(AgentModel, JudgeModel, PromptVersion);

    public static Run Start(
        RunId id,
        TicketId ticketId,
        string customerMessage,
        RunMode mode,
        int? scenario = null,
        string? subject = null,
        Language language = Language.En,
        bool senderIsCustomer = false,
        RunProvenance? provenance = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id.Value);
        ArgumentException.ThrowIfNullOrWhiteSpace(ticketId.Value);

        return new Run
        {
            Id = id,
            TicketId = ticketId,
            CustomerMessage = customerMessage ?? "",
            Subject = subject?.Trim() ?? "",
            Mode = mode,
            Scenario = scenario,
            Language = language,
            SenderIsCustomer = senderIsCustomer,
            AgentModel = provenance?.AgentModel ?? "",
            JudgeModel = provenance?.JudgeModel ?? "",
            PromptVersion = provenance?.PromptVersion ?? "",
        };
    }

    // The quote goes only to the customer who wrote it: a verified sender, and a reply on this run's ticket.
    private string SubjectFor(SentReply reply) =>
        reply.Key.TicketId == TicketId ? ReplySubject : $"Re: ticket {reply.Key.TicketId}";

    private string QuoteFor(SentReply reply) =>
        SenderIsCustomer && reply.Key.TicketId == TicketId ? CustomerMessage : "";

    /// <summary>
    /// What the models were asked so far in this run. The count only grows: a figure lower than
    /// the one already recorded (a session that started over) is ignored.
    /// </summary>
    public void RecordUsage(ModelUsage usage)
    {
        if (usage.Calls < ModelCalls)
            return;

        ModelCalls = usage.Calls;
        InputTokens = usage.InputTokens;
        OutputTokens = usage.OutputTokens;
        ModelMilliseconds = usage.Milliseconds;
    }

    /// <summary>
    /// Ends the run as failed. What already reached the reply gateway before the failure is still
    /// recorded, and raises ReplySent: a reply the policy let out is delivered even when the agent
    /// broke right after sending it. Nothing waits for a person any more: nobody could resume it.
    /// </summary>
    public void Fail(string error, IReadOnlyCollection<SentReply>? sent = null)
    {
        if (sent is not null)
            RecordSent(sent);

        Status = RunStatus.Failed;
        Error = error;
        PendingReviews = [];
    }

    /// <summary>Records where the agent stopped: still waiting for people, or done. Each new delivery raises ReplySent.</summary>
    public void Advance(bool awaitingReview, IReadOnlyList<ApprovalPrompt> pendingReviews, string finalText, IReadOnlyCollection<SentReply> sent)
    {
        RecordSent(sent);
        Status = awaitingReview ? RunStatus.AwaitingReview : RunStatus.Completed;
        PendingReviews = [.. pendingReviews];
        FinalText = finalText;
    }

    private void RecordSent(IReadOnlyCollection<SentReply> sent)
    {
        foreach (var reply in sent.Where(s => Sent.All(known => known.Key != s.Key)))
        {
            RaiseDomainEvent(new ReplySentDomainEvent(
                Id,
                reply.Key.TicketId,
                reply.Key.TextHash,
                reply.Recipient,
                reply.Channel.ToString(),
                SubjectFor(reply),
                reply.Text,
                Language,
                QuoteFor(reply)));
        }

        // The gateway knows what left; the run knows what its channel reported since: keep that.
        Sent = [.. sent.Select(s => Sent.FirstOrDefault(known => known.Key == s.Key) ?? s)];
    }

    /// <summary>
    /// Records what the channel reported for a sent reply. The first outcome stands: a report that
    /// arrives again, or late, changes nothing.
    /// </summary>
    public Result RecordDelivery(TicketId ticketId, string textHash, bool delivered, string? error = null)
    {
        if (Sent.FirstOrDefault(s => s.Key.TicketId == ticketId && s.Key.TextHash == textHash) is not { } reply)
            return Result.Failure(RunErrors.ReplyNotSent(Id, ticketId, textHash));

        if (reply.Delivery != DeliveryStatus.Queued)
            return Result.Success();

        var reported = delivered ? reply.Delivered() : reply.Failed(error ?? "");
        Sent = [.. Sent.Select(s => s.Key == reply.Key ? reported : s)];
        return Result.Success();
    }

    /// <summary>A review can be taken only once the run has started, and only on a review that is pending.</summary>
    public Result CanReview(string callId)
    {
        if (Status is RunStatus.Starting or RunStatus.Failed)
            return Result.Failure(RunErrors.Starting(Error));

        return PendingReviews.Any(p => p.CallId == callId)
            ? Result.Success()
            : Result.Failure(RunErrors.NoPendingReview(callId));
    }
}
