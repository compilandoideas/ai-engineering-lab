using System.Diagnostics;
using HitlSendReply.Common.Application.Behaviors;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Common;

/// <summary>Each command and query is one span: its name, how it ended, and the error's code when it failed.</summary>
public class TracingDecoratorTests
{
    private sealed record Greet(
        bool Works) : ICommand<string>;

    private sealed record Look : IQuery<string>;

    private sealed class Handler : ICommandHandler<Greet, string>, IQueryHandler<Look, string>
    {
        public Task<Result<string>> Handle(Greet command, CancellationToken cancellationToken) =>
            Task.FromResult(command.Works
                ? Result.Success("hello")
                : Result.Failure<string>(Error.Conflict("Greetings.Taken", "Ana already greeted: 'hello'.")));

        public Task<Result<string>> Handle(Look query, CancellationToken cancellationToken) => throw new InvalidOperationException("boom");
    }

    // Spans of this test only: other tests run at the same time and start their own.
    private static List<Activity> Listen(string name)
    {
        var spans = new List<Activity>();
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ApplicationTelemetry.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity =>
            {
                if (activity.OperationName == name)
                    lock (spans)
                        spans.Add(activity);
            },
        };
        ActivitySource.AddActivityListener(listener);

        return spans;
    }

    [Fact]
    public async Task A_command_that_works_is_a_span_that_ended_well()
    {
        var spans = Listen("command Greet");

        await new TracingDecorator.CommandHandlerT<Greet, string>(new Handler()).Handle(new Greet(Works: true), CancellationToken.None);

        var span = Assert.Single(spans);
        Assert.Equal(ActivityStatusCode.Ok, span.Status);
        Assert.Equal("command", span.GetTagItem("request.kind"));
        Assert.Equal("Greet", span.GetTagItem("request.name"));
    }

    [Fact]
    public async Task A_command_that_fails_carries_the_error_code_and_not_its_description()
    {
        var spans = Listen("command Greet");

        var result = await new TracingDecorator.CommandHandlerT<Greet, string>(new Handler()).Handle(new Greet(Works: false), CancellationToken.None);

        var span = Assert.Single(spans, s => s.Status == ActivityStatusCode.Error);
        Assert.True(result.IsFailure);
        Assert.Equal("Greetings.Taken", span.GetTagItem("error.code"));
        Assert.DoesNotContain(span.TagObjects, tag => tag.Value is string text && text.Contains("Ana", StringComparison.Ordinal));
        Assert.Equal("Greetings.Taken", span.StatusDescription);
    }

    [Fact]
    public async Task A_query_that_throws_is_a_failed_span_and_the_exception_still_leaves()
    {
        var spans = Listen("query Look");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => new TracingDecorator.QueryHandler<Look, string>(new Handler()).Handle(new Look(), CancellationToken.None));

        var span = Assert.Single(spans);
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Equal("InvalidOperationException", span.GetTagItem("error.type"));
    }
}
