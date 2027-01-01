using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Orders.IntegrationEvents;
using HitlSendReply.Modules.Replies.Application.Tickets.OpenTicket;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Presentation.Consumers;

/// <summary>
/// A customer was created in the Orders module: their email ticket is opened, so what they write is
/// answered. A failure to open it throws, so the event bus retries; opening twice is harmless.
/// </summary>
internal sealed class CustomerCreatedIntegrationEventHandler(ICommandHandler<OpenTicketCommand, TicketId> openTicket)
    : IntegrationEventHandler<CustomerCreatedIntegrationEvent>
{
    public override async Task Handle(CustomerCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var opened = await openTicket.Handle(
            new OpenTicketCommand(
                integrationEvent.Address,
                integrationEvent.Language),
            cancellationToken);

        if (opened.IsFailure)
            throw new HitlSendReplyException(nameof(OpenTicketCommand), opened.Error);
    }
}
