using HitlSendReply.Modules.Replies.Domain.Tickets;
using System.Net;
using System.Net.Http.Json;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Domain.Runs;
using RunMode = HitlSendReply.Modules.Replies.Domain.Runs.RunMode;
using RunStatus = HitlSendReply.Contracts.Replies.Runs.RunStatus;
using HitlSendReply.Modules.Replies.IntegrationTests.Api;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// A run kept in the repository whose agent session this process does not hold (as after a restart,
/// with a persistent repository): it can still be read, as it was saved, but not reviewed, since no
/// agent is there to resume.
/// </summary>
public class InactiveRunTests
{
    [Fact]
    public async Task A_run_without_its_agent_session_can_be_read_but_not_reviewed()
    {
        using var factory = new RunsApiTests.ApiFactory();
        var http = factory.CreateClient();
        await factory.Services.GetRequiredService<IRunRepository>().AddAsync(Run.Start(new RunId("orphan-run"), new TicketId("T-1002"), "hi", RunMode.Scenario));

        var read = await http.GetAsync("/api/runs/orphan-run");
        var review = await http.PostAsJsonAsync("/api/runs/orphan-run/reviews/any-call", new ReviewRequest(true, null, "reviewer@test"));

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Conflict), (read.StatusCode, review.StatusCode));
        var run = await read.Content.ReadFromJsonAsync<RunDto>();
        Assert.Equal(("orphan-run", RunStatus.Starting), (run!.RunId, run.Status));
    }
}
