using System.Globalization;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Tickets.OpenTicket;

/// <summary>
/// One open email ticket per customer. Idempotent by address: a customer who already has a ticket
/// keeps it, so a repeated event opens nothing. The orders are not copied here: a ticket reads
/// them from the system of record whenever it is loaded.
/// </summary>
internal sealed class OpenTicketCommandHandler(ITicketDirectory directory) : ICommandHandler<OpenTicketCommand, TicketId>
{
    /// <summary>New tickets are numbered after this, apart from the sample ones (T-1001 to T-1005).</summary>
    private const int FirstNumber = 2001;

    // Two customers created at once would read the same last number and take the same id: one
    // ticket is opened at a time. One API instance is assumed, as for the runs.
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);

    public async Task<Result<TicketId>> Handle(OpenTicketCommand command, CancellationToken cancellationToken)
    {
        var address = command.CustomerAddress.Trim();

        if (address.Length == 0)
            return Result.Failure<TicketId>(TicketErrors.AddressRequired);

        await OneAtATime.WaitAsync(cancellationToken);

        try
        {
            return await OpenAsync(address, command.Language, cancellationToken);
        }
        finally
        {
            OneAtATime.Release();
        }
    }

    private async Task<Result<TicketId>> OpenAsync(string address, string languageCode, CancellationToken cancellationToken)
    {
        IReadOnlyList<Ticket> all =
        [
            .. await directory.ForAsync(Language.En, cancellationToken),
            .. await directory.ForAsync(Language.Es, cancellationToken),
        ];

        if (all.FirstOrDefault(t => string.Equals(t.CustomerAddress, address, StringComparison.OrdinalIgnoreCase)) is { } existing)
            return existing.Id;

        var language = string.Equals(languageCode, "es", StringComparison.OrdinalIgnoreCase) ? Language.Es : Language.En;
        var ticket = Ticket.Create(NextId(all), address, Channel.Email, isClosed: false, orders: [], language);
        await directory.AddAsync(ticket, cancellationToken);
        return ticket.Id;
    }

    // Unique across both languages, so a ticket id in a subject points to one ticket.
    private static TicketId NextId(IReadOnlyList<Ticket> all)
    {
        var last = all
            .Select(t => int.TryParse(t.Id.Value.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max();
        return new TicketId(string.Create(CultureInfo.InvariantCulture, $"T-{Math.Max(last + 1, FirstNumber):0000}"));
    }
}
