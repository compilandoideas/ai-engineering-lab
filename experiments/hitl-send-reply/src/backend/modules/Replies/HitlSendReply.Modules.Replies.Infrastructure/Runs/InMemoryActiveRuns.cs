using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Runs;
using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Runs;

/// <summary>The runs this process is driving, for the life of the process.</summary>
public sealed class InMemoryActiveRuns : IActiveRuns
{
    private readonly ConcurrentDictionary<RunId, ActiveRun> _runs = new();

    public void Add(RunId runId, ActiveRun active) => _runs[runId] = active;

    public ActiveRun? Find(RunId runId) => _runs.GetValueOrDefault(runId);

    /// <summary>Forgets every run: what they were doing is no longer wanted (a demo reset).</summary>
    public void Clear() => _runs.Clear();
}
