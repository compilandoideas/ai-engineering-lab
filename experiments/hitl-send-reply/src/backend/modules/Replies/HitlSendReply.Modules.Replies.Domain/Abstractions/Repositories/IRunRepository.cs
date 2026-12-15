using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>Where runs are kept. In memory today; a database would add a unit of work to save changes.</summary>
public interface IRunRepository
{
    Task<Run?> FindAsync(string runId, CancellationToken cancellationToken = default);

    Task AddAsync(Run run, CancellationToken cancellationToken = default);

    /// <summary>Saves the run as it stands now (status, pending reviews, sent replies).</summary>
    Task UpdateAsync(Run run, CancellationToken cancellationToken = default);
}
