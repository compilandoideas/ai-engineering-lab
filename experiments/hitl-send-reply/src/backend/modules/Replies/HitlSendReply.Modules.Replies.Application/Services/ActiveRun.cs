using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Services;

/// <summary>
/// What a run needs while the process runs it, next to the <see cref="Run"/> aggregate kept in the
/// repository: its isolated session (agent, reply gateway, audit), the paused agent run, and the gate that
/// lets one caller at a time start or resume it. A run started from an inbound email starts in the
/// background, so AgentRun is null while it is starting.
/// </summary>
public sealed class ActiveRun(RunSession session)
{
    private volatile IReplyRun? _agentRun;

    public RunSession Session { get; } = session;

    public IReplyRun? AgentRun => _agentRun;

    /// <summary>Completes when a background start has finished, whatever its outcome.</summary>
    public Task Started { get; private set; } = Task.CompletedTask;

    /// <summary>A run is started or resumed by one caller at a time.</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    /// <summary>
    /// Starts the agent in the background. The run records where it stopped (or why it failed), and
    /// <paramref name="settle"/> then saves it with the events it raised.
    /// </summary>
    public void StartInBackground(Run run, Func<Task<IReplyRun>> start, Action<Exception> onFailure, Func<Run, Task> settle) =>
        Started = Task.Run(async () =>
        {
            await Gate.WaitAsync();

            try
            {
                try
                {
                    _agentRun = await start();
                    await SyncAsync(run);
                }
                catch (Exception ex)
                {
                    // Nobody awaits this task: the failure is kept on the run, where GET /api/runs shows it.
                    // What the agent sent before it broke is recorded too, so it is still delivered.
                    if (_agentRun is null)
                        run.Fail(ex.Message, await Session.Gateway.SentAsync());

                    // A run that failed still cost what it asked before failing.
                    RecordUsage(run);

                    onFailure(ex);
                }

                await settle(run);
            }
            catch (Exception ex)
            {
                onFailure(ex);
            }
            finally
            {
                Gate.Release();
            }
        });

    private void RecordUsage(Run run)
    {
        if (Session.Usage is { } meter)
            run.RecordUsage(meter.Snapshot());
    }

    /// <summary>Copies where the agent stopped, and what the reply gateway delivered, onto the run.</summary>
    public async Task SyncAsync(Run run, CancellationToken cancellationToken = default)
    {
        RecordUsage(run);

        if (_agentRun is not { } agent)
            return;

        run.Advance(
            agent.Status == ReplyRunStatus.AwaitingReview,
            agent.PendingReviews,
            agent.FinalText,
            await Session.Gateway.SentAsync(cancellationToken));
    }
}
