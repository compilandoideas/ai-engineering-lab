using System.Collections.Concurrent;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>
/// Runs live as long as the process. The aggregate is held by reference, so a save only dispatches
/// the events the run raised, in a scope of their own. Built without a container (unit tests), the
/// events stay on the run.
/// </summary>
public sealed class InMemoryRunRepository(IServiceScopeFactory? scopes = null) : IRunRepository
{
    private readonly ConcurrentDictionary<string, Run> _runs = new();

    public Task<Run?> FindAsync(string runId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_runs.GetValueOrDefault(runId));

    public Task<IReadOnlyList<Run>> ListForTicketAsync(string ticketId, Language language, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Run>>([.. _runs.Values.Where(r => r.TicketId == ticketId && r.Language == language)]);

    public Task AddAsync(Run run, CancellationToken cancellationToken = default)
    {
        _runs[run.Id] = run;
        return DispatchAsync(run, cancellationToken);
    }

    public Task UpdateAsync(Run run, CancellationToken cancellationToken = default) => DispatchAsync(run, cancellationToken);

    private async Task DispatchAsync(Run run, CancellationToken cancellationToken)
    {
        if (scopes is null)
            return;

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>().DispatchAsync(run, cancellationToken);
    }
}
