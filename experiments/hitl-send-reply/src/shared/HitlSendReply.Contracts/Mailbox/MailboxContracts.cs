using System.Text.Json.Serialization;

namespace HitlSendReply.Contracts.Mailbox;

/// <summary>
/// Where an email is in its life: saved, handed to the agent (or not), then what the run did.
/// Notified means the agent accepted it and is drafting; AwaitingReview, Sent, Blocked and
/// RunFailed are read back from the run.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<EmailStatus>))]
public enum EmailStatus { Received, Notified, NotifyFailed, Unmatched, AwaitingReview, Sent, Blocked, RunFailed }

public static class SupportMailbox
{
    /// <summary>Every simulated email is addressed to the support inbox.</summary>
    public const string Address = "support@example.com";
}

/// <summary>The contract between the support screens and the Inbox service's mailbox (not the Agent API).</summary>
public sealed record EmailRowDto(
    Guid Id,
    string From,
    string To,
    string Subject,
    string Body,
    DateTimeOffset ReceivedAt,
    EmailStatus Status,
    string? TicketId,
    string? RunId,
    string? Detail,
    EmailReplyDto? Reply = null);

/// <summary>Where a reply that needed a person stands. It starts Pending; the first decision is final.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReplyStatus>))]
public enum ReplyStatus { Pending, Approved, Rejected }

/// <summary>A reply the agent drafted and the policy sent to a person, as kept in email_replies.</summary>
public sealed record EmailReplyDto(
    Guid Id,
    string CallId,
    string Recipient,
    string Text,
    ReplyStatus Status,
    string? Reason,
    string? Reviewer,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt,
    string? FinalText = null,
    bool Edited = false);

/// <summary>
/// The inbox categories: where an email stands in the human-in-the-loop flow. Review: a reply waits
/// for a person. Agent: the agent is drafting. NotSent: blocked, or no ticket matched. Failed: the
/// email never reached the agent, the run failed, or the agent lost the run.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<MailFolder>))]
public enum MailFolder { All, Review, Agent, Sent, NotSent, Failed }

public sealed record FolderCountDto(
    MailFolder Folder,
    int Count);

/// <summary>One page of the folder asked for, and how many emails every folder holds (with the same search).</summary>
public sealed record EmailPageDto(
    IReadOnlyList<EmailRowDto> Items,
    int Total,
    IReadOnlyList<FolderCountDto>? Folders = null);

/// <summary>An email a customer writes to support, sent from the simulator. It always goes to <see cref="SupportMailbox.Address"/>.</summary>
public sealed record SendCustomerEmailRequest(
    string From,
    string Subject,
    string Body);
