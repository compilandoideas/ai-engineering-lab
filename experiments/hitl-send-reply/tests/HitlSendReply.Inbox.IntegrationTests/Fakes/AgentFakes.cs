using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Inbox.Mailbox;

namespace HitlSendReply.Inbox.IntegrationTests.Fakes;

/// <summary>The Agent API's webhook, as the mailbox sees it: what it was given and what it answers.</summary>
internal sealed class FakeNotifier : IInboundEmailNotifier
{
    public List<InboundEmailRequest> Received { get; } = [];
    public Exception? Failure { get; set; }
    public InboundEmailResult Result { get; set; } = new(InboundEmailStatus.Started, "run-1", "T-1002", null);

    public Task<InboundEmailResult> NotifyAsync(InboundEmail email, CancellationToken cancellationToken)
    {
        Received.Add(new InboundEmailRequest(email.Id.ToString("n"), email.From, email.Subject, email.Body, email.ReceivedAt));
        return Failure is null ? Task.FromResult(Result) : Task.FromException<InboundEmailResult>(Failure);
    }
}

internal sealed class FakeRuns : IRunStatusReader
{
    public EmailStatus? Status { get; set; } = EmailStatus.AwaitingReview;

    public string? Error { get; set; }

    public List<PendingReply> Pending { get; } = [];

    public List<ReplyVerdict> Verdicts { get; } = [];

    public Task<RunState?> ReadAsync(string runId, CancellationToken cancellationToken) =>
        Task.FromResult(Status is { } status ? new RunState(status, Error, [.. Pending], [.. Verdicts]) : null);
}
