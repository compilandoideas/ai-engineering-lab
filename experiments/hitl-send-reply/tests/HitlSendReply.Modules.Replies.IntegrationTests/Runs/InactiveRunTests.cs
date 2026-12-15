using System.Net;
using System.Net.Http.Json;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.IntegrationTests.Api;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Runs;

/// <summary>
/// A run kept in the repository whose agent session this process does not hold (as after a restart,
/// with a persistent repository): it is a conflict, not a missing run.
/// </summary>
public class InactiveRunTests
{
    [Fact]
    public async Task A_run_without_its_agent_session_is_a_conflict_to_read_and_to_review()
    {
        using var factory = new RunsApiTests.ApiFactory();
        var http = factory.CreateClient();
        await factory.Services.GetRequiredService<IRunRepository>().AddAsync(Run.Start("orphan-run", "T-1002", "hi"));

        var read = await http.GetAsync("/api/runs/orphan-run");
        var review = await http.PostAsJsonAsync("/api/runs/orphan-run/reviews/any-call", new ReviewRequest(true, null, "reviewer@test"));

        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.Conflict), (read.StatusCode, review.StatusCode));
    }
}
