using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>
/// The run and the integration events it publishes are saved in one transaction (Wolverine's outbox
/// in Postgres): an event leaves only when the run is saved, and a run that cannot be saved
/// publishes nothing.
/// </summary>
public sealed class OutboxTests(RepliesDatabase database) : IClassFixture<RepliesDatabase>
{
    private static Run RunThatSent(string runId, string text)
    {
        var run = Run.Start(new RunId(runId), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario, subject: "Package arrived damaged", senderIsCustomer: true);
        run.Advance(awaitingReview: false, [], "Done.",
            [SentReply.Create(ReplyKey.For(new TicketId("T-1002"), text), "li.wang@example.com", Channel.Email, text, DateTimeOffset.UtcNow)]);
        return run;
    }

    private async Task<long> IncomingEnvelopesAsync()
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("select count(*) from wolverine.wolverine_incoming_envelopes", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    [DockerFact]
    public async Task A_saved_run_publishes_its_reply_to_the_other_modules()
    {
        var runId = Guid.NewGuid().ToString("n");
        var runs = database.Services.GetRequiredService<IRunRepository>();

        await runs.AddAsync(RunThatSent(runId, "Your order shipped on November 12."));

        var published = await database.Received.WaitForAsync(runId);
        Assert.NotNull(published);
        Assert.Equal(("Re: Package arrived damaged", "Your order shipped on November 12."), (published.Subject, published.Text));
        Assert.Equal("Package arrived damaged", (await runs.FindAsync(new RunId(runId)))!.Subject);
    }

    [DockerFact]
    public async Task A_run_that_cannot_be_saved_publishes_nothing()
    {
        var runId = Guid.NewGuid().ToString("n");
        var runs = database.Services.GetRequiredService<IRunRepository>();
        await runs.AddAsync(Run.Start(new RunId(runId), new TicketId("T-1002"), "hi", RunMode.Scenario));
        var before = await IncomingEnvelopesAsync();

        // Same id again: the insert fails on the primary key, after the event was handed to the outbox.
        await Assert.ThrowsAsync<DbUpdateException>(() => runs.AddAsync(RunThatSent(runId, "Never delivered.")));

        Assert.Null(await database.Received.WaitForAsync(runId, TimeSpan.FromSeconds(2)));
        Assert.Equal(before, await IncomingEnvelopesAsync());
    }
}
