using HitlSendReply.Inbox.Ingestion;

namespace HitlSendReply.Inbox.IntegrationTests.Fakes;

/// <summary>A mail server in memory: messages are unread until marked, like in Mailpit.</summary>
internal sealed class FakeMailboxSource : IMailboxSource
{
    private readonly List<SourceMessage> _messages = [];

    public HashSet<string> Read { get; } = [];

    public SourceMessage Add(string from, string subject, string body = "Hello.", string to = "support@example.com", string? messageId = null)
    {
        var message = new SourceMessage(
            $"src-{_messages.Count + 1}",
            messageId ?? $"{Guid.NewGuid():n}@customer.example",
            from,
            [to],
            subject,
            body,
            DateTimeOffset.UtcNow.AddMinutes(-5));
        _messages.Add(message);
        return message;
    }

    public Task<IReadOnlyList<UnreadMessage>> ListUnreadAsync(string address, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<UnreadMessage>>(_messages
            .Where(m => !Read.Contains(m.SourceId) && m.To.Contains(address, StringComparer.OrdinalIgnoreCase))
            .Select(m => new UnreadMessage(m.SourceId, m.MessageId))
            .ToList());

    public Task<SourceMessage> ReadAsync(string sourceId, CancellationToken cancellationToken) =>
        Task.FromResult(_messages.Single(m => m.SourceId == sourceId));

    public Task MarkReadAsync(string sourceId, CancellationToken cancellationToken)
    {
        Read.Add(sourceId);
        return Task.CompletedTask;
    }
}
