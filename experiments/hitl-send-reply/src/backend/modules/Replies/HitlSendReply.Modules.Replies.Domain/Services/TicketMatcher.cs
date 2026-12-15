using System.Text.RegularExpressions;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Services;

/// <summary>
/// Finds the ticket an email belongs to: by the sender's address, else by a ticket id in the
/// subject ("Re: T-1002"). Matching only picks the ticket. The reply always goes to the ticket's
/// address, so a forged From with a ticket id in the subject cannot redirect anything.
/// </summary>
public sealed partial class TicketMatcher(ITicketDirectory directory) : ITicketMatcher
{
    public async Task<Ticket?> MatchAsync(string from, string subject, CancellationToken cancellationToken = default)
    {
        var address = from.Trim();
        foreach (var language in Languages)
        {
            var tickets = await directory.ForAsync(language, cancellationToken);
            if (tickets.FirstOrDefault(t => string.Equals(t.CustomerAddress, address, StringComparison.OrdinalIgnoreCase)) is { } bySender)
            {
                return bySender;
            }
        }

        // Ticket ids are the same in both sample sets; without a known sender, English is assumed.
        return TicketId().Match(subject) is { Success: true } id
            ? (await directory.ForAsync(Language.En, cancellationToken)).FirstOrDefault(t => t.Id == id.Value)
            : null;
    }

    private static readonly Language[] Languages = [Language.En, Language.Es];

    [GeneratedRegex(@"\bT-\d{4}\b")]
    private static partial Regex TicketId();
}
