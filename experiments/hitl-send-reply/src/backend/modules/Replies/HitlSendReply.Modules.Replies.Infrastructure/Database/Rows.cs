namespace HitlSendReply.Modules.Replies.Infrastructure.Database;

// Rows of the stores that are records, not aggregates: what was sent, authorized, rejected, audited
// and received. Each is keyed by its run, so runs stay isolated as they were in memory.

/// <summary>A reply the gateway delivered. The key (run, ticket, text hash) makes sending idempotent.</summary>
internal sealed class SentReplyRow
{
    public required string RunId { get; init; }

    public required string TicketId { get; init; }

    public required string TextHash { get; init; }

    public required string Recipient { get; init; }

    public required string Channel { get; init; }

    public required string Text { get; init; }

    public required DateTimeOffset SentAt { get; init; }
}

/// <summary>Who authorized an exact text in a run.</summary>
internal sealed class ApprovalRow
{
    public required string RunId { get; init; }

    public required string TicketId { get; init; }

    public required string TextHash { get; init; }

    public required string AuthorizedBy { get; set; }
}

/// <summary>A text a person rejected in a run, and why.</summary>
internal sealed class RejectionRow
{
    public required string RunId { get; init; }

    public required string TicketId { get; init; }

    public required string TextHash { get; init; }

    public required string Reason { get; set; }
}

/// <summary>One audit entry of a run, in the order it was recorded.</summary>
internal sealed class AuditEntryRow
{
    public long Id { get; init; }

    public required string RunId { get; init; }

    public required DateTimeOffset At { get; init; }

    public required string Event { get; init; }

    public string? CallId { get; init; }

    public required string TicketId { get; init; }

    public required string TextHash { get; init; }

    public string? Recipient { get; init; }

    public string? Channel { get; init; }

    public string? Outcome { get; init; }

    public string? Stage { get; init; }

    public string? Reason { get; init; }

    public string? Actor { get; init; }
}

/// <summary>What an inbound email produced. Claimed first, so the first delivery of an email id wins.</summary>
internal sealed class InboundEmailRow
{
    public required string EmailId { get; init; }

    public bool Registered { get; set; }

    public string? Status { get; set; }

    public string? RunId { get; set; }

    public string? TicketId { get; set; }

    public string? Reason { get; set; }
}
