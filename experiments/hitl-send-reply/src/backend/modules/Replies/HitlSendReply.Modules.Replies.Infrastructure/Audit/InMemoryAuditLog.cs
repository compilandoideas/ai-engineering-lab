using HitlSendReply.Modules.Replies.Domain.Tickets;
using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using System.Text.Json;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;

namespace HitlSendReply.Modules.Replies.Infrastructure.Audit;

/// <summary>In-memory audit log, optionally mirrored to a JSONL file.</summary>
public sealed class InMemoryAuditLog(TimeProvider clock, string? jsonlPath = null) : IAuditLog
{
    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly ConcurrentQueue<AuditEntry> _entries = new();
    private readonly Lock _fileLock = new();

    public Task<IReadOnlyList<AuditEntry>> EntriesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AuditEntry>>(_entries.ToList());

    public Task<AuditEntry> RecordAsync(
        string @event,
        string? callId,
        TicketId ticketId,
        string textHash,
        string? recipient = null,
        string? channel = null,
        string? outcome = null,
        string? stage = null,
        string? reason = null,
        string? actor = null,
        CancellationToken cancellationToken = default)
    {
        var entry = new AuditEntry(clock.GetUtcNow(), @event, callId, ticketId.Value, textHash,
            recipient, channel, outcome, stage, reason, actor);
        _entries.Enqueue(entry);

        if (jsonlPath is not null)
        {
            lock (_fileLock)
            {
                File.AppendAllText(jsonlPath, JsonSerializer.Serialize(entry, Json) + Environment.NewLine);
            }
        }

        return Task.FromResult(entry);
    }
}
