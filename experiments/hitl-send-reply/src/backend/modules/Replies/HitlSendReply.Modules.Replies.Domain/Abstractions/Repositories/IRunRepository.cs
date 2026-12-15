using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>
/// Where runs are kept. Saving a run also hands the events it raised to their handlers, in the same
/// transaction: what a handler publishes for other modules is stored with the run, or not at all.
/// </summary>
public interface IRunRepository
{
    Task<Run?> FindAsync(string runId, CancellationToken cancellationToken = default);

    /// <summary>Saves a new run and dispatches the events it raised.</summary>
    Task AddAsync(Run run, CancellationToken cancellationToken = default);

    /// <summary>Saves the run as it stands now (status, pending reviews, sent replies) and dispatches the events it raised.</summary>
    Task UpdateAsync(Run run, CancellationToken cancellationToken = default);
}
