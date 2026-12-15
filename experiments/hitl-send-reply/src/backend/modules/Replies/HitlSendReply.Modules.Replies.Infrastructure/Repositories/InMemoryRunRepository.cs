using System.Collections.Concurrent;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>Runs live as long as the process. The aggregate is held by reference, so changes need no save.</summary>
public sealed class InMemoryRunRepository : IRunRepository
{
    private readonly ConcurrentDictionary<string, Run> _runs = new();

    public Task<Run?> FindAsync(string runId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_runs.GetValueOrDefault(runId));

    public Task AddAsync(Run run, CancellationToken cancellationToken = default)
    {
        _runs[run.Id] = run;
        return Task.CompletedTask;
    }

    // The aggregate is held by reference: there is nothing to save.
    public Task UpdateAsync(Run run, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
