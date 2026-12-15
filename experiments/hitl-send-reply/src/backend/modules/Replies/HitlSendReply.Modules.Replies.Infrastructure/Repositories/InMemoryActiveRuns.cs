using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>The runs this process is driving, for the life of the process.</summary>
public sealed class InMemoryActiveRuns : IActiveRuns
{
    private readonly ConcurrentDictionary<string, ActiveRun> _runs = new();

    public void Add(string runId, ActiveRun active) => _runs[runId] = active;

    public ActiveRun? Find(string runId) => _runs.GetValueOrDefault(runId);
}
