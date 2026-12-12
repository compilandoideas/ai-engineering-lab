using System.Collections.Concurrent;

namespace HitlSendReply.Modules.Replies.Application.Runs;

/// <summary>In memory: runs live as long as the process. A persistent store would serialize the MAF session.</summary>
public sealed class RunStore
{
    private readonly ConcurrentDictionary<string, RunEntry> _runs = new();

    public void Add(RunEntry entry) => _runs[entry.Run.Id] = entry;

    public RunEntry? Find(string id) => _runs.GetValueOrDefault(id);
}
