using System.Net.Http.Json;

namespace HitlSendReply.Customer.Mail;

/// <summary>
/// The customer's mail, through Mailpit's HTTP API: the send API puts the email in Mailpit as SMTP
/// would (Mailpit gives it its Message-ID), and the Inbox service's poller picks it up from there.
/// </summary>
public sealed class MailpitClient(HttpClient http)
{
    public const string Support = "support@example.com";

    public async Task SendAsync(
        string from,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var email = new SendRequest(
            new Party(from, Customers.DisplayName(from)),
            [new Party(Support, "Support")],
            subject,
            body);
        using var response = await http.PostAsJsonAsync("api/v1/send", email, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// The customer's emails, both ways, newest first. Only the search: it does not mark anything read.
    /// Opening an email to support would, and then the Inbox service would never see it.
    /// </summary>
    public async Task<IReadOnlyList<MailSummary>> ListAsync(string address, CancellationToken cancellationToken = default)
    {
        var query = Uri.EscapeDataString($"addressed:\"{address}\"");
        var found = await http.GetFromJsonAsync<SearchResult>($"api/v1/search?query={query}&limit=50", cancellationToken);
        return (found?.Messages ?? []).Select(m => new MailSummary(
                m.ID,
                m.From?.Address ?? "",
                m.Subject ?? "",
                m.Snippet ?? "",
                m.Created,
                ToSupport: m.To?.Any(t => string.Equals(t.Address, Support, StringComparison.OrdinalIgnoreCase)) == true))
            .ToList();
    }

    /// <summary>The whole text of a reply to the customer. Never of an email to support: see <see cref="ListAsync"/>.</summary>
    public async Task<string> OpenReplyAsync(MailSummary reply, CancellationToken cancellationToken = default)
    {
        if (reply.ToSupport)
        {
            throw new InvalidOperationException("An email to support is not opened: it would be marked read before the Inbox service sees it.");
        }

        var message = await http.GetFromJsonAsync<Message>($"api/v1/message/{Uri.EscapeDataString(reply.Id)}", cancellationToken);
        return message?.Text ?? "";
    }

    private sealed record SendRequest(
        Party From,
        IReadOnlyList<Party> To,
        string Subject,
        string Text);

    private sealed record Party(
        string Email,
        string Name);

    private sealed record SearchResult(
        IReadOnlyList<Summary>? Messages);

    private sealed record Summary(
        string ID,
        Contact? From,
        IReadOnlyList<Contact>? To,
        string? Subject,
        string? Snippet,
        DateTimeOffset Created);

    private sealed record Contact(
        string? Address);

    private sealed record Message(
        string? Text);
}

/// <summary>One email in the customer's list: sent to support, or a reply from support.</summary>
public sealed record MailSummary(
    string Id,
    string From,
    string Subject,
    string Snippet,
    DateTimeOffset Created,
    bool ToSupport);
