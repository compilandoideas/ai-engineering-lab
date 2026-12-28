using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Runs.MarkDelivery;

/// <summary>
/// What the channel reported for a sent reply, keyed as the reply (run, ticket, text hash): delivered,
/// or failed with the reason.
/// </summary>
public sealed record MarkDeliveryCommand(
    RunId RunId,
    TicketId TicketId,
    string TextHash,
    bool Delivered,
    string? Error = null)
    : ICommand;
