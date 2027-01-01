using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>What a run asked of the models is saved with it: the inbox shows it after a restart too.</summary>
public sealed class RunUsageStoreTests(RepliesDatabase database) : IClassFixture<RepliesDatabase>
{
    [DockerFact]
    public async Task The_model_use_of_a_run_is_read_back_as_it_was_saved()
    {
        var runs = database.Services.GetRequiredService<IRunRepository>();
        var runId = Guid.NewGuid().ToString("n");
        var run = Run.Start(new RunId(runId), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Live, subject: "Package arrived damaged");
        await runs.AddAsync(run);

        run.RecordUsage(new ModelUsage(3, 1240, 210, 2400));
        await runs.UpdateAsync(run);

        var read = (await runs.FindAsync(new RunId(runId)))!;
        Assert.Equal(new ModelUsage(3, 1240, 210, 2400), read.Usage);
        Assert.Equal(ModelUsage.None, Run.Start(new RunId("other"), new TicketId("T-1002"), "Hi.", RunMode.Scenario).Usage);
    }
}
