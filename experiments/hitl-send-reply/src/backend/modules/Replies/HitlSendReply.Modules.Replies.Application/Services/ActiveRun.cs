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
public sealed class ActiveRun(RunSession session, TimeSpan? settleRetryPause = null)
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
                    await FailAsync(run, ex);
                    onFailure(ex);
                }

                await SettleAsync(run, settle);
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

    /// <summary>How many times saving the run is tried when it starts.</summary>
    public const int SettleAttempts = 3;

    private readonly TimeSpan _settleRetryPause = settleRetryPause ?? TimeSpan.FromSeconds(1);

    /// <summary>
    /// Ends the run as failed after the agent broke, at its start or while it continued after a
    /// review. What the agent sent before it broke is recorded too, so it is still delivered, and the
    /// run still cost what it asked. The run keeps a sentence a reviewer may read, never the
    /// exception's own message. The caller saves the run and logs the exception.
    /// </summary>
    public async Task FailAsync(Run run, Exception failure)
    {
        IReadOnlyCollection<SentReply>? sent = null;

        try
        {
            sent = await Session.Gateway.SentAsync();
        }
        catch (Exception)
        {
            // What left cannot be read now (the store is down): the run still ends as failed, and
            // the replies are recorded when the process next starts.
        }

        run.Fail(RunFailure.Describe(failure), sent);
        RecordUsage(run);
    }

    // A run that was not saved would stay "starting" for ever: a passing failure of the store gets
    // more than one try. The last failure goes to the caller, which logs it.
    private async Task SettleAsync(Run run, Func<Run, Task> settle)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await settle(run);
                return;
            }
            catch (Exception) when (attempt < SettleAttempts)
            {
                await Task.Delay(_settleRetryPause * attempt);
            }
        }
    }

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
