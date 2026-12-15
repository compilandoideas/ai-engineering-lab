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
    private readonly IngestionFailures _failures = new();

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
        return await new InboxIngestion(_source, mailbox, _failures, NullLogger<InboxIngestion>.Instance).PollAsync(CancellationToken.None);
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
    public async Task A_message_that_keeps_failing_is_set_aside_after_its_last_attempt_and_the_others_go_on()
    {
        var broken = _source.Add("ana.perez@example.com", "Unreadable");
        _source.Unreadable.Add(broken.SourceId);
        var fine = _source.Add("li.wang@example.com", "Package arrived damaged");

        Assert.Equal(1, await PollAsync());
        for (var poll = 2; poll < IngestionFailures.MaxAttempts; poll++)
        {
            await PollAsync();
            Assert.DoesNotContain(broken.SourceId, _source.Read);
        }

        await PollAsync();

        Assert.Contains(broken.SourceId, _source.Read);
        Assert.Contains(fine.SourceId, _source.Read);
        await using var db = NewDb();
        Assert.Equal("li.wang@example.com", (await db.Emails.SingleAsync()).From);
    }

    [DockerFact]
    public async Task Headers_longer_than_their_columns_are_cut_so_the_email_is_still_received()
    {
        _source.Add("ana.perez@example.com", new string('x', 600), "Hello\0 there.");

        Assert.Equal(1, await PollAsync());

        await using var db = NewDb();
        var email = await db.Emails.SingleAsync();
        Assert.Equal(MailboxDbContext.SubjectLength, email.Subject.Length);
        Assert.Equal("Hello there.", email.Body);
    }

    [DockerFact]
    public async Task A_message_not_addressed_to_support_is_marked_read_and_not_received()
    {
        var other = _source.Add("ana.perez@example.com", "Hi", to: "sales@example.com");

        Assert.Equal(0, await PollAsync());

        Assert.Contains(other.SourceId, _source.Read);
        await using var db = NewDb();
        Assert.Empty(await db.Emails.ToListAsync());
    }

    [DockerFact]
    public async Task Another_sender_reusing_a_Message_ID_does_not_drop_the_email()
    {
        _source.Add("mallory@example.com", "First", messageId: "shared@example.com");
        _source.Add("ana.perez@example.com", "Where is my order?", messageId: "shared@example.com");

        Assert.Equal(2, await PollAsync());

        await using var db = NewDb();
        Assert.Equal(2, await db.Emails.CountAsync());
    }

    [DockerFact]
    public async Task The_Date_header_is_believed_only_within_the_last_week_and_never_ahead_of_now()
    {
        _source.Add("ana.perez@example.com", "From the future", sentAt: DateTimeOffset.UtcNow.AddYears(1));
        _source.Add("li.wang@example.com", "From long ago", sentAt: DateTimeOffset.UtcNow.AddYears(-1));

        await PollAsync();

        await using var db = NewDb();
        var future = await db.Emails.SingleAsync(e => e.Subject == "From the future");
        var past = await db.Emails.SingleAsync(e => e.Subject == "From long ago");
        Assert.True(future.ReceivedAt <= DateTimeOffset.UtcNow);
        Assert.InRange(DateTimeOffset.UtcNow - past.ReceivedAt, MailboxService.SentAtWindow - TimeSpan.FromMinutes(1), MailboxService.SentAtWindow + TimeSpan.FromMinutes(1));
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
