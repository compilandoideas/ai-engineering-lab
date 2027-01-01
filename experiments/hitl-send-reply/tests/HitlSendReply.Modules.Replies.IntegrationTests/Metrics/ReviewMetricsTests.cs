using System.Net;
using System.Net.Http.Json;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies.Metrics;
using HitlSendReply.Modules.Replies.Application.Metrics.GetReviewMetrics;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Audit;
using HitlSendReply.Modules.Replies.IntegrationTests.Api;
using HitlSendReply.Modules.Replies.IntegrationTests.Database;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Metrics;

/// <summary>The agent's numbers are counted over every saved run, and served by the API.</summary>
public sealed class ReviewMetricsTests(RepliesDatabase database) : IClassFixture<RepliesDatabase>
{
    [DockerFact]
    public async Task The_metrics_count_the_saved_audit_and_add_up_the_runs()
    {
        var runs = database.Services.GetRequiredService<IRunRepository>();
        var sent = Run.Start(new RunId("metrics-sent"), new TicketId("T-1001"), "Where is my order?", RunMode.Live);
        sent.RecordUsage(new ModelUsage(3, 1200, 200, 2000));
        var reviewed = Run.Start(new RunId("metrics-reviewed"), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Live);
        reviewed.RecordUsage(new ModelUsage(4, 1800, 300, 3000));
        var failed = Run.Start(new RunId("metrics-failed"), new TicketId("T-1002"), "hi", RunMode.Scenario);
        failed.Fail("The model did not answer.");

        foreach (var run in (Run[])[sent, reviewed, failed])
            await runs.AddAsync(run);

        var auto = new AuditLog(database.Contexts, "metrics-sent", TimeProvider.System);
        await auto.RecordAsync("policy-decision", "call-1", new TicketId("T-1001"), "hash-1", outcome: "AutoSend", stage: "Judge");
        await auto.RecordAsync("sent", "call-1", new TicketId("T-1001"), "hash-1");
        var human = new AuditLog(database.Contexts, "metrics-reviewed", TimeProvider.System);
        await human.RecordAsync("policy-decision", "call-1", new TicketId("T-1002"), "hash-2", outcome: "NeedsHuman", stage: "Judge");
        await human.RecordAsync("human-edited", "call-1", new TicketId("T-1002"), "hash-3", actor: "luis");

        await using var scope = database.Services.CreateAsyncScope();
        var metrics = (await scope.ServiceProvider.GetRequiredService<IQueryHandler<GetReviewMetricsQuery, ReviewMetricsDto>>()
            .Handle(new GetReviewMetricsQuery(), CancellationToken.None)).Value;

        Assert.Equal(2, metrics.Drafts);
        Assert.Equal(1, metrics.AutoSent);
        Assert.Equal(1, metrics.Edited);
        Assert.Equal(1, metrics.EditRate);
        Assert.Equal(0.5, metrics.AutoSendRate);
        Assert.NotNull(metrics.MedianSecondsToReview);
        Assert.Equal([new ReviewReasonDto("Judge", 1)], metrics.ReviewReasons);
        Assert.Equal(new ModelTotalsDto(3, 2, 1, 7, 3000, 500, 5000), metrics.Models);
    }

    [Fact]
    public async Task The_api_serves_the_metrics_and_answers_zeros_before_any_run()
    {
        using var factory = new RunsApiTests.ApiFactory();

        var response = await factory.CreateClient().GetAsync("/api/metrics/review");
        var metrics = await response.Content.ReadFromJsonAsync<ReviewMetricsDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, metrics!.Drafts);
        Assert.Equal(0, metrics.Models.Runs);
    }
}
