using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// Wraps a model for one run: each call is a span (which model, in which role, how many tokens) and
/// is added to the run's meter. The prompt and the answer are never recorded: they carry what the
/// customer wrote. A run that spent its budget is refused before the model is reached. The model underneath is shared by every run, so disposing this leaves it alone.
/// </summary>
public sealed class MeteredChatClient(IChatClient inner, string role, string model, ModelUsageMeter meter) : DelegatingChatClient(inner)
{
    /// <summary>The source every host listens to (ServiceDefaults adds "HitlSendReply.*").</summary>
    public const string SourceName = "HitlSendReply.Llm";

    private static readonly ActivitySource Source = new(SourceName);

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        meter.EnsureWithinBudget();

        using var activity = Start();
        var watch = Stopwatch.StartNew();

        try
        {
            var response = await base.GetResponseAsync(messages, options, cancellationToken);
            Record(activity, response.Usage, watch.Elapsed);

            return response;
        }
        catch (Exception exception)
        {
            Fail(activity, exception, watch.Elapsed);
            throw;
        }
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        meter.EnsureWithinBudget();

        using var activity = Start();
        var watch = Stopwatch.StartNew();
        var usage = new UsageDetails();
        await using var updates = base.GetStreamingResponseAsync(messages, options, cancellationToken).GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            ChatResponseUpdate update;

            try
            {
                if (!await updates.MoveNextAsync())
                    break;

                update = updates.Current;
            }
            catch (Exception exception)
            {
                Fail(activity, exception, watch.Elapsed);
                throw;
            }

            foreach (var reported in update.Contents.OfType<UsageContent>())
                usage.Add(reported.Details);

            yield return update;
        }

        Record(activity, usage, watch.Elapsed);
    }

    // The shared model outlives the run.
    protected override void Dispose(bool disposing)
    {
    }

    private Activity? Start()
    {
        var activity = Source.StartActivity($"chat {model}", ActivityKind.Client);
        activity?.SetTag("gen_ai.operation.name", "chat");
        activity?.SetTag("gen_ai.request.model", model);
        activity?.SetTag("hitl.model.role", role);

        return activity;
    }

    private void Record(Activity? activity, UsageDetails? usage, TimeSpan elapsed)
    {
        var input = usage?.InputTokenCount ?? 0;
        var output = usage?.OutputTokenCount ?? 0;
        meter.Add(input, output, elapsed);
        activity?.SetTag("gen_ai.usage.input_tokens", input);
        activity?.SetTag("gen_ai.usage.output_tokens", output);
        activity?.SetStatus(ActivityStatusCode.Ok);
    }

    // A call that failed still took its time; it reports no tokens.
    private void Fail(Activity? activity, Exception exception, TimeSpan elapsed)
    {
        meter.Add(0, 0, elapsed);
        activity?.SetTag("error.type", exception.GetType().Name);
        activity?.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
    }
}
