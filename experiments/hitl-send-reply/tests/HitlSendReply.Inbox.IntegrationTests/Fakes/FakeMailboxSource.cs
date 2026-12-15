using HitlSendReply.Inbox.Ingestion;

namespace HitlSendReply.Inbox.IntegrationTests.Fakes;

/// <summary>
/// A mail server in memory: messages are unread until marked, like in Mailpit. Its search is loose (it
/// lists every unread message, as a search would that matched support in Cc), and a message can be
/// made unreadable to stand for one that always fails.
/// </summary>
internal sealed class FakeMailboxSource : IMailboxSource
{
    private readonly List<SourceMessage> _messages = [];

    public HashSet<string> Read { get; } = [];

    public HashSet<string> Unreadable { get; } = [];

    public SourceMessage Add(string from, string subject, string body = "Hello.", string to = "support@example.com",
        string? messageId = null, DateTimeOffset? sentAt = null)
    {
        var message = new SourceMessage(
            $"src-{_messages.Count + 1}",
            messageId ?? $"{Guid.NewGuid():n}@customer.example",
            from,
            [to],
            subject,
            body,
            sentAt ?? DateTimeOffset.UtcNow.AddMinutes(-5));
        _messages.Add(message);
        return message;
    }

    public Task<IReadOnlyList<UnreadMessage>> ListUnreadAsync(string address, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<UnreadMessage>>(_messages
            .Where(m => !Read.Contains(m.SourceId))
            .Select(m => new UnreadMessage(m.SourceId, m.MessageId, m.From))
            .ToList());

    public Task<SourceMessage> ReadAsync(string sourceId, CancellationToken cancellationToken) =>
        Unreadable.Contains(sourceId)
            ? Task.FromException<SourceMessage>(new InvalidOperationException("The message cannot be read."))
            : Task.FromResult(_messages.Single(m => m.SourceId == sourceId));

    public Task MarkReadAsync(string sourceId, CancellationToken cancellationToken)
    {
        Read.Add(sourceId);
        return Task.CompletedTask;
    }
}
