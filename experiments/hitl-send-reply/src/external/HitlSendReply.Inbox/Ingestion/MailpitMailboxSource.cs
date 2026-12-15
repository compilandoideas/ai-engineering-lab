using System.Net.Http.Json;

namespace HitlSendReply.Inbox.Ingestion;

/// <summary>
/// Reads the support inbox from Mailpit's REST API (/api/v1): search the unread messages to an
/// address, read one, mark it read. A message with no Message-ID header gets one from its Mailpit id,
/// so it is still received once.
/// </summary>
internal sealed class MailpitMailboxSource(HttpClient http) : IMailboxSource
{
    private const int PageSize = 50;

    public async Task<IReadOnlyList<UnreadMessage>> ListUnreadAsync(string address, CancellationToken cancellationToken)
    {
        var query = Uri.EscapeDataString($"to:{address} is:unread");
        var page = await http.GetFromJsonAsync<SearchResult>($"api/v1/search?query={query}&limit={PageSize}", cancellationToken);

        // Mailpit lists the newest first; they are received in the order they arrived.
        return (page?.Messages ?? []).AsEnumerable().Reverse()
            .Select(m => new UnreadMessage(m.ID, MessageIdOf(m.ID, m.MessageID), m.From?.Address ?? ""))
            .ToList();
    }

    public async Task<SourceMessage> ReadAsync(string sourceId, CancellationToken cancellationToken)
    {
        var message = await http.GetFromJsonAsync<Message>($"api/v1/message/{Uri.EscapeDataString(sourceId)}", cancellationToken)
            ?? throw new InvalidOperationException($"Mailpit returned no message {sourceId}.");

        return new SourceMessage(
            message.ID,
            MessageIdOf(message.ID, message.MessageID),
            message.From?.Address ?? "",
            [.. (message.To ?? []).Select(to => to.Address)],
            message.Subject ?? "",
            (message.Text ?? "").ReplaceLineEndings("\n").Trim(),
            message.Date);
    }

    public async Task MarkReadAsync(string sourceId, CancellationToken cancellationToken)
    {
        using var response = await http.PutAsJsonAsync("api/v1/messages", new MarkRead([sourceId], Read: true), cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static string MessageIdOf(string sourceId, string? messageId) =>
        string.IsNullOrWhiteSpace(messageId) ? $"mailpit-{sourceId}" : messageId;

    private sealed record SearchResult(
        IReadOnlyList<Summary>? Messages);

    private sealed record Summary(
        string ID,
        string? MessageID,
        Contact? From);

    private sealed record Message(
        string ID,
        string? MessageID,
        Contact? From,
        IReadOnlyList<Contact>? To,
        string? Subject,
        string? Text,
        DateTimeOffset Date);

    private sealed record Contact(
        string Address);

    private sealed record MarkRead(
        IReadOnlyList<string> IDs,
        bool Read);
}
