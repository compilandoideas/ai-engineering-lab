using System.Collections.Concurrent;

namespace HitlSendReply.Inbox.Ingestion;

/// <summary>
/// How many polls in a row each message has failed, by its id in the source. A message that fails
/// <see cref="MaxAttempts"/> times is set aside (marked read and logged as an error) so it cannot hold
/// the poll back forever. Kept in memory: after a restart a message gets its attempts again.
/// </summary>
public sealed class IngestionFailures
{
    public const int MaxAttempts = 5;

    private readonly ConcurrentDictionary<string, int> _attempts = new();

    /// <summary>Counts one more failure; true when the message has used up its attempts.</summary>
    public bool Fail(string sourceId) => _attempts.AddOrUpdate(sourceId, 1, (_, count) => count + 1) >= MaxAttempts;

    public void Forget(string sourceId) => _attempts.TryRemove(sourceId, out _);
}
