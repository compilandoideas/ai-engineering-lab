using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>
/// Where runs are kept. Saving a run also hands the events it raised to their handlers, in the same
/// transaction: what a handler publishes for other modules is stored with the run, or not at all.
/// </summary>
public interface IRunRepository
{
    Task<Run?> FindAsync(RunId runId, CancellationToken cancellationToken = default);

    /// <summary>Every run on one ticket of a language, in no particular order.</summary>
    Task<IReadOnlyList<Run>> ListForTicketAsync(TicketId ticketId, Language language, CancellationToken cancellationToken = default);

    /// <summary>Saves a new run and dispatches the events it raised.</summary>
    Task AddAsync(Run run, CancellationToken cancellationToken = default);

    /// <summary>Saves the run as it stands now (status, pending reviews, sent replies) and dispatches the events it raised.</summary>
    Task UpdateAsync(Run run, CancellationToken cancellationToken = default);
}
