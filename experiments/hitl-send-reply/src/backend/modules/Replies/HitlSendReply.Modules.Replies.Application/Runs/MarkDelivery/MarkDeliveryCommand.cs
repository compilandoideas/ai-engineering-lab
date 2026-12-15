using HitlSendReply.Common.Application.Messaging;

namespace HitlSendReply.Modules.Replies.Application.Runs.MarkDelivery;

/// <summary>
/// What the channel reported for a sent reply, keyed as the reply (run, ticket, text hash): delivered,
/// or failed with the reason.
/// </summary>
public sealed record MarkDeliveryCommand(
    string RunId,
    string TicketId,
    string TextHash,
    bool Delivered,
    string? Error = null)
    : ICommand;
