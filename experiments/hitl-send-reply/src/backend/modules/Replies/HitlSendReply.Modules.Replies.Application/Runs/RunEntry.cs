using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs;

/// <summary>
/// A run as the process holds it: the <see cref="Domain.Runs.Run"/> aggregate, its isolated session
/// (agent, outbox, audit) and the paused agent run. A run started from an inbound email is registered
/// first and starts in the background, so AgentRun is null while it is starting.
/// </summary>
public sealed class RunEntry(Run run, RunSession session)
{
    private volatile IReplyRun? _agentRun;

    public Run Run { get; } = run;

    public RunSession Session { get; } = session;

    public IReplyRun? AgentRun => _agentRun;

    /// <summary>Completes when a background start has finished, whatever its outcome.</summary>
    public Task Started { get; private set; } = Task.CompletedTask;

    /// <summary>A run is started or resumed by one caller at a time.</summary>
    public SemaphoreSlim Gate { get; } = new(1, 1);

    /// <summary>
    /// Starts the agent in the background. The run records where it stopped (or why it failed), and
    /// <paramref name="publish"/> then dispatches the events it raised.
    /// </summary>
    public void StartInBackground(Func<Task<IReplyRun>> start, Action<Exception> onFailure, Func<Run, Task>? publish = null) =>
        Started = Task.Run(async () =>
        {
            await Gate.WaitAsync();
            try
            {
                _agentRun = await start();
                Sync();
                if (publish is not null)
                {
                    await publish(Run);
                }
            }
            catch (Exception ex)
            {
                // Nobody awaits this task: the failure is kept on the run, where GET /api/runs shows it.
                if (_agentRun is null)
                {
                    Run.Fail(ex.Message);
                }

                onFailure(ex);
            }
            finally
            {
                Gate.Release();
            }
        });

    /// <summary>Copies where the agent stopped, and what the outbox delivered, onto the run.</summary>
    public void Sync()
    {
        if (_agentRun is not { } agent)
        {
            return;
        }

        Run.Advance(agent.Status == ReplyRunStatus.AwaitingReview, agent.PendingReviews, agent.FinalText, Session.Outbox.Sent);
    }
}
