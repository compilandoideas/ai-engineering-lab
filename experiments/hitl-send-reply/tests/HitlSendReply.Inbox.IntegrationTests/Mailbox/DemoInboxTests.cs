using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Mailbox;
using HitlSendReply.Inbox.Seeding;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using Xunit;

namespace HitlSendReply.Inbox.IntegrationTests.Mailbox;

/// <summary>The demo inbox: the emails the seeder hands to the agent.</summary>
public sealed class DemoInboxTests
{
    private static readonly TicketMatcher Matcher = new(new InMemoryTicketDirectory());

    [Fact]
    public async Task Demo_emails_cover_the_review_cases_and_senders_with_no_ticket()
    {
        var emails = DemoMailboxSeeder.Emails;
        var matched = new List<Ticket?>();

        foreach (var email in emails)
        {
            matched.Add(await Matcher.MatchAsync(email.From, email.Subject));
        }

        var tickets = matched.Select(t => t?.Id.Value).ToList();

        Assert.Equal(emails.Count, emails.Select(e => (e.From, e.Subject)).Distinct().Count());
        Assert.All(emails, e => Assert.DoesNotMatch(@"\d{2}:\d{2}|\d{10,}", e.Subject));
        Assert.Equal(2, tickets.Count(t => t is null));
        Assert.Equal(["T-1001", "T-1002", "T-1003", "T-1005"], tickets.OfType<string>().Distinct().Order());
        Assert.Contains(matched, t => t is { Language: Language.Es });
        Assert.Contains(matched, t => t is { Language: Language.En });
    }
}
