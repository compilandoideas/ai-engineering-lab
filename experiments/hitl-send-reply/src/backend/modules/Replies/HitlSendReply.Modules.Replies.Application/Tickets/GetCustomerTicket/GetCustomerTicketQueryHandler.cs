using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Replies.Tickets;
using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Tickets.GetCustomerTicket;

internal sealed class GetCustomerTicketQueryHandler(ITicketDirectory directory) : IQueryHandler<GetCustomerTicketQuery, TicketDto>
{
    public async Task<Result<TicketDto>> Handle(GetCustomerTicketQuery query, CancellationToken cancellationToken)
    {
        var address = (query.Address ?? "").Trim();
        if (address.Length == 0)
        {
            return Result.Failure<TicketDto>(TicketErrors.AddressRequired);
        }

        // The same order the matcher follows for an email: English first, then Spanish.
        foreach (var language in new[] { Language.En, Language.Es })
        {
            var tickets = await directory.ForAsync(language, cancellationToken);
            if (tickets.FirstOrDefault(t => string.Equals(t.CustomerAddress, address, StringComparison.OrdinalIgnoreCase)) is { } ticket)
            {
                return ticket.ToDto();
            }
        }

        return Result.Failure<TicketDto>(TicketErrors.NoneForAddress);
    }
}
