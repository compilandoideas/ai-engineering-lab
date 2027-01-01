using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>
/// Two callers read the same run and both save it: the second would write over what the first
/// saved. Postgres changes the row's version (xmin) on every write, so the second save is refused
/// and nothing is lost.
/// </summary>
public sealed class RunConcurrencyTests(RepliesDatabase database) : IClassFixture<RepliesDatabase>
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

    [DockerFact]
    public async Task A_save_that_read_the_run_before_another_save_is_refused()
    {
        var runId = await RunThatSentAsync();
        var first = (await Runs.FindAsync(new RunId(runId)))!;
        var second = (await Runs.FindAsync(new RunId(runId)))!;

        first.RecordDelivery(new TicketId("T-1002"), TextHash, delivered: true);
        await Runs.UpdateAsync(first);

        second.Fail("Stopped by someone who had not seen the delivery.");
        var conflict = await Assert.ThrowsAsync<ConcurrencyConflictException>(() => Runs.UpdateAsync(second));

        var saved = (await Runs.FindAsync(new RunId(runId)))!;
        Assert.Contains(runId, conflict.Message, StringComparison.Ordinal);
        Assert.Equal(DeliveryStatus.Delivered, Assert.Single(saved.Sent).Delivery);
        Assert.NotEqual(RunStatus.Failed, saved.Status);
    }

    [DockerFact]
    public async Task The_same_object_can_be_saved_again_after_its_own_save()
    {
        // A run this process drives is added and then saved again from the same object.
        var runId = Guid.NewGuid().ToString("n");
        var run = Run.Start(new RunId(runId), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario, subject: "Package arrived damaged");
        await Runs.AddAsync(run);

        run.Fail("The model did not answer.");
        await Runs.UpdateAsync(run);
        run.ClearDomainEvents();
        await Runs.UpdateAsync(run);

        Assert.Equal(RunStatus.Failed, (await Runs.FindAsync(new RunId(runId)))!.Status);
    }

    [DockerFact]
    public async Task Reading_after_the_other_save_goes_through()
    {
        var runId = await RunThatSentAsync();
        var first = (await Runs.FindAsync(new RunId(runId)))!;
        first.RecordDelivery(new TicketId("T-1002"), TextHash, delivered: true);
        await Runs.UpdateAsync(first);

        var after = (await Runs.FindAsync(new RunId(runId)))!;
        after.Fail("Stopped after the delivery was recorded.");
        await Runs.UpdateAsync(after);

        Assert.Equal(RunStatus.Failed, (await Runs.FindAsync(new RunId(runId)))!.Status);
    }
}
