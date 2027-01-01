using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>
/// What Notifications reports for a sent email comes back over Wolverine (inbox in Postgres) and is
/// recorded on the run's sent reply: delivered, or failed with the reason. A report that arrives
/// again, or contradicts an earlier one, changes nothing and does not fail.
/// </summary>
public sealed class DeliveryReportTests(RepliesDatabase database) : IClassFixture<RepliesDatabase>
{
    private const string Text = "Your order shipped on November 12.";
    private static readonly string TextHash = ReplyKey.For(new TicketId("T-1002"), Text).TextHash;

    private IRunRepository Runs => database.Services.GetRequiredService<IRunRepository>();

    private async Task<string> RunThatSentAsync()
    {
        var runId = Guid.NewGuid().ToString("n");
        var run = Run.Start(new RunId(runId), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario, subject: "Package arrived damaged");
        run.Advance(awaitingReview: false, [], "Done.",
            [SentReply.Create(ReplyKey.For(new TicketId("T-1002"), Text), "li.wang@example.com", Channel.Email, Text, DateTimeOffset.UtcNow)]);
        await Runs.AddAsync(run);
        return runId;
    }

    private async Task PublishAsync(IIntegrationEvent report)
    {
        await using var scope = database.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventBus>().PublishAsync(report);
    }

    private static EmailDeliveredIntegrationEvent Delivered(string runId) =>
        new(Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), runId, "T-1002", TextHash, DateTimeOffset.UtcNow);

    private static EmailFailedIntegrationEvent Failed(string runId, string error) =>
        new(Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), runId, "T-1002", TextHash, error);

    private async Task<SentReply> SentWhenAsync(string runId, Func<SentReply, bool> done)
    {
        var sent = Assert.Single((await Runs.FindAsync(new RunId(runId)))!.Sent);

        for (var i = 0; i < 100 && !done(sent); i++)
        {
            await Task.Delay(100);
            sent = Assert.Single((await Runs.FindAsync(new RunId(runId)))!.Sent);
        }

        return sent;
    }

    private async Task<long> DeadLettersAsync()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("select count(*) from wolverine.wolverine_dead_letters", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    [DockerFact]
    public async Task A_delivered_email_marks_the_reply_as_delivered()
    {
        var runId = await RunThatSentAsync();
        Assert.Equal(DeliveryStatus.Queued, Assert.Single((await Runs.FindAsync(new RunId(runId)))!.Sent).Delivery);

        await PublishAsync(Delivered(runId));

        Assert.Equal(DeliveryStatus.Delivered, (await SentWhenAsync(runId, s => s.Delivery != DeliveryStatus.Queued)).Delivery);
    }

    [DockerFact]
    public async Task A_failed_email_marks_the_reply_as_failed_with_the_reason()
    {
        var runId = await RunThatSentAsync();

        await PublishAsync(Failed(runId, "SMTP 550 MailboxUnavailable"));

        var sent = await SentWhenAsync(runId, s => s.Delivery != DeliveryStatus.Queued);
        Assert.Equal((DeliveryStatus.Failed, "SMTP 550 MailboxUnavailable"), (sent.Delivery, sent.DeliveryError));
    }

    [DockerFact]
    public async Task A_report_that_arrives_again_changes_nothing_and_does_not_fail()
    {
        var runId = await RunThatSentAsync();
        var deadLetters = await DeadLettersAsync();
        await PublishAsync(Delivered(runId));
        await SentWhenAsync(runId, s => s.Delivery != DeliveryStatus.Queued);

        await PublishAsync(Delivered(runId));
        await PublishAsync(Failed(runId, "late"));
        await Task.Delay(TimeSpan.FromSeconds(2));

        var sent = Assert.Single((await Runs.FindAsync(new RunId(runId)))!.Sent);
        Assert.Equal((DeliveryStatus.Delivered, null), (sent.Delivery, sent.DeliveryError));
        Assert.Equal(deadLetters, await DeadLettersAsync());
    }
}
