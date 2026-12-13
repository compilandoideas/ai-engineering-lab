using System.Text.Json.Serialization;

namespace HitlSendReply.Contracts.Replies;

[JsonConverter(typeof(JsonStringEnumConverter<InboundEmailStatus>))]
public enum InboundEmailStatus { Started, Unmatched, Duplicate }

/// <summary>
/// Started: the run is registered and starts in the background (202; read it at /api/runs/{RunId},
/// status Starting until the agent has drafted). Unmatched: no ticket for this email. Duplicate:
/// RunId of the first delivery.
/// </summary>
public sealed record InboundEmailResult(
    InboundEmailStatus Status,
    string? RunId,
    string? TicketId,
    string? Reason);

[JsonConverter(typeof(JsonStringEnumConverter<RunMode>))]
/// <summary>Live: a real model drafts. Scenario: no model is configured and a designed case plays the agent.</summary>
public enum RunMode { Scenario, Live }

[JsonConverter(typeof(JsonStringEnumConverter<RunStatus>))]
public enum RunStatus { AwaitingReview, Completed, Starting, Failed }

/// <summary>What the policy decided and why. Outcome: Block, NeedsHuman or AutoSend.</summary>
public sealed record DecisionDto(
    string Outcome,
    string Stage,
    string Reason);

/// <summary>What the reviewer must see: the exact text, where it goes (from the ticket) and why it stopped.</summary>
public sealed record PendingReviewDto(
    string CallId,
    string TicketId,
    string Recipient,
    string Channel,
    string Text,
    DecisionDto Decision);

public sealed record SentReplyDto(
    string TicketId,
    string Recipient,
    string Channel,
    string Text,
    string TextHash,
    DateTimeOffset SentAt);

public sealed record AuditEntryDto(
    DateTimeOffset At,
    string Event,
    string? CallId,
    string TicketId,
    string TextHash,
    string? Recipient,
    string? Channel,
    string? Outcome,
    string? Stage,
    string? Reason,
    string? Actor);

public sealed record RunDto(
    string RunId,
    RunMode Mode,
    int? Scenario,
    string TicketId,
    string CustomerMessage,
    RunStatus Status,
    IReadOnlyList<PendingReviewDto> PendingReviews,
    IReadOnlyList<SentReplyDto> Sent,
    IReadOnlyList<AuditEntryDto> Audit,
    string AgentReply,
    string? Error = null);

public sealed record OrderDto(
    string Id,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    decimal Total,
    string Currency);

public sealed record TicketDto(
    string Id,
    string CustomerAddress,
    string Channel,
    bool IsClosed,
    string Language,
    OrderDto Order);
