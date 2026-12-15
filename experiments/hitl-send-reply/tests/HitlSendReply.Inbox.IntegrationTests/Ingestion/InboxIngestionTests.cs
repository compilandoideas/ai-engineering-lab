using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Inbox.Ingestion;
using HitlSendReply.Inbox.IntegrationTests.Fakes;
using HitlSendReply.Inbox.Mailbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;
using Xunit;

namespace HitlSendReply.Inbox.IntegrationTests.Ingestion;

/// <summary>
/// One poll of the support inbox against a real Postgres, with the mail server and the agent faked:
/// each message is received once, marked read only after it is saved, and handed to the agent.
/// </summary>
public sealed class InboxIngestionTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder(Environment.GetEnvironmentVariable("TESTCONTAINERS_POSTGRES_IMAGE") ?? "postgres:17").Build();

    private readonly FakeMailboxSource _source = new();
    private readonly FakeNotifier _notifier = new();
    private readonly FakeRuns _runs = new();

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is null)
        {
            await _postgres.StartAsync();
            await using var db = NewDb();
            await db.Database.MigrateAsync();
        }
    }

    public async Task DisposeAsync()
    {
        if (new DockerFactAttribute().Skip is null)
        {
            await _postgres.DisposeAsync();
        }
    }

    private MailboxDbContext NewDb() =>
        new(new DbContextOptionsBuilder<MailboxDbContext>().UseNpgsql(
            _postgres.GetConnectionString(),
            npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, MailboxDbContext.Schema)).Options);

    private async Task<int> PollAsync()
    {
        await using var db = NewDb();
        var mailbox = new MailboxService(db, _notifier, _runs, TimeProvider.System, NullLogger<MailboxService>.Instance);
        return await new InboxIngestion(_source, mailbox, NullLogger<InboxIngestion>.Instance).PollAsync(CancellationToken.None);
    }

    [DockerFact]
    public async Task A_new_message_is_saved_marked_read_and_handed_to_the_agent()
    {
        var message = _source.Add("ana.perez@example.com", "Where is my order?", "Has A-1042 shipped?");

        Assert.Equal(1, await PollAsync());

        await using var db = NewDb();
        var email = await db.Emails.SingleAsync();
        Assert.Equal((message.MessageId, "ana.perez@example.com", "Where is my order?", "Has A-1042 shipped?"),
            (email.MessageId, email.From, email.Subject, email.Body));
        Assert.Equal(message.SentAt.ToUnixTimeSeconds(), email.ReceivedAt.ToUnixTimeSeconds());
        Assert.Equal(EmailStatus.AwaitingReview, email.Status);
        Assert.Contains(message.SourceId, _source.Read);
        Assert.Equal(email.Id.ToString("n"), Assert.Single(_notifier.Received).EmailId);
    }

    [DockerFact]
    public async Task A_message_read_again_is_not_received_twice()
    {
        var first = _source.Add("ana.perez@example.com", "Where is my order?");
        await PollAsync();
        // The same email unread again (Mailpit restored it, or another copy came in).
        _source.Read.Clear();
        _source.Add("ana.perez@example.com", "Where is my order?", messageId: first.MessageId);

        Assert.Equal(0, await PollAsync());

        await using var db = NewDb();
        Assert.Equal(1, await db.Emails.CountAsync());
        Assert.Single(_notifier.Received);
        Assert.Equal(2, _source.Read.Count);
    }

    [DockerFact]
    public async Task A_message_that_cannot_be_saved_stays_unread_and_the_others_go_on()
    {
        var broken = _source.Add("ana.perez@example.com", new string('x', 600));
        var fine = _source.Add("li.wang@example.com", "Package arrived damaged");

        Assert.Equal(1, await PollAsync());

        Assert.DoesNotContain(broken.SourceId, _source.Read);
        Assert.Contains(fine.SourceId, _source.Read);
        await using var db = NewDb();
        Assert.Equal("li.wang@example.com", (await db.Emails.SingleAsync()).From);
    }

    [DockerFact]
    public async Task When_the_agent_is_down_the_message_is_kept_as_NotifyFailed_and_not_read_again()
    {
        _notifier.Failure = new HttpRequestException("connection refused");
        var message = _source.Add("ana.perez@example.com", "Where is my order?");

        Assert.Equal(1, await PollAsync());
        Assert.Equal(0, await PollAsync());

        await using var db = NewDb();
        Assert.Equal(EmailStatus.NotifyFailed, (await db.Emails.SingleAsync()).Status);
        Assert.Contains(message.SourceId, _source.Read);
    }

    [DockerFact]
    public async Task A_sender_with_no_ticket_is_received_as_Unmatched()
    {
        _notifier.Result = new InboundEmailResult(InboundEmailStatus.Unmatched, null, null, "No ticket for this sender.");
        _source.Add("someone@example.org", "Hello");

        await PollAsync();

        await using var db = NewDb();
        Assert.Equal(EmailStatus.Unmatched, (await db.Emails.SingleAsync()).Status);
    }
}
