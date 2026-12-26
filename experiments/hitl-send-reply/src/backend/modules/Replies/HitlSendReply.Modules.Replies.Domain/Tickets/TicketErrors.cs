using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

public static class TicketErrors
{
    public static readonly Error AddressRequired =
        Error.Problem("Tickets.AddressRequired", "A ticket needs the address of its customer.");

    // No address in the text: errors end up in logs, and an address is personal data.
    public static readonly Error NoneForAddress =
        Error.NotFound("Tickets.NoneForAddress", "There is no ticket for this address.");
}
