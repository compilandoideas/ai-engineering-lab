using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>Runs live as long as the process. The aggregate is held by reference, so changes need no save.</summary>
public sealed class InMemoryRunRepository : IRunRepository
{
    private readonly ConcurrentDictionary<string, Run> _runs = new();

    public Run? Find(string runId) => _runs.GetValueOrDefault(runId);

    public void Add(Run run) => _runs[run.Id] = run;
}
