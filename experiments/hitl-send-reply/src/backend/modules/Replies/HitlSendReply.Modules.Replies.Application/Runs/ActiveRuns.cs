using System.Collections.Concurrent;

namespace HitlSendReply.Modules.Replies.Application.Runs;

/// <summary>
/// The runs this process is driving, by run id. Not a repository: an agent session cannot be saved,
/// so a run whose process ended keeps its state in <see cref="Domain.Runs.IRunRepository"/> but can
/// no longer be resumed.
/// </summary>
public sealed class ActiveRuns
{
    private readonly ConcurrentDictionary<string, ActiveRun> _runs = new();

    public void Add(string runId, ActiveRun active) => _runs[runId] = active;

    public ActiveRun? Find(string runId) => _runs.GetValueOrDefault(runId);
}
