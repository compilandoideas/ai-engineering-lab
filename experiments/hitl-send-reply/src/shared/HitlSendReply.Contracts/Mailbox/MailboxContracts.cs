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

/// <summary>The contract between the screen and the Inbox service's mailbox (not the Agent API).</summary>
public sealed record ComposeEmailRequest(
    string From,
    string Subject,
    string Body);

/// <summary>
/// What composing answers: the email went out by SMTP to the mail server, with this Message-ID. It
/// shows up in the inbox when the Inbox service receives it (GET /mailbox/emails/by-message-id/{id}).
/// </summary>
public sealed record ComposedEmailDto(
    string MessageId);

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
