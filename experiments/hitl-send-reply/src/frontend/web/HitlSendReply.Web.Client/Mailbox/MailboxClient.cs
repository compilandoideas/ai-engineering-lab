using HitlSendReply.Contracts.Mailbox;
using System.Net.Http.Json;

namespace HitlSendReply.Web.Client.Mailbox;

/// <summary>The screen's calls to the mailbox (/mailbox/emails: the Inbox service, through the Web server), not to the Agent API.</summary>
public sealed class MailboxClient(HttpClient http)
{
    public async Task<EmailPageDto> ListAsync(string? search, string? sort, bool descending, int page, int pageSize,
        MailFolder folder = MailFolder.All, CancellationToken cancellationToken = default)
    {
        var query = $"mailbox/emails?page={page}&pageSize={pageSize}&desc={descending.ToString().ToLowerInvariant()}"
            + (string.IsNullOrWhiteSpace(search) ? "" : $"&search={Uri.EscapeDataString(search)}")
            + (string.IsNullOrWhiteSpace(sort) ? "" : $"&sort={Uri.EscapeDataString(sort)}")
            + (folder == MailFolder.All ? "" : $"&folder={folder}");
        return await http.GetFromJsonAsync<EmailPageDto>(query, cancellationToken) ?? new EmailPageDto([], 0);
    }

    public async Task<EmailRowDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync($"mailbox/emails/{id}", cancellationToken);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<EmailRowDto>(cancellationToken) : null;
    }

    /// <summary>
    /// Sends the email (SMTP, through the Web server) and waits for the Inbox service to receive it: one
    /// look a second, for up to 15 seconds. Null when it has not arrived by then; it still will.
    /// </summary>
    public async Task<EmailRowDto?> SubmitAsync(ComposeEmailRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("mailbox/emails", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var sent = await response.Content.ReadFromJsonAsync<ComposedEmailDto>(cancellationToken)
            ?? throw new HttpRequestException("The Web server did not say which email it sent.");

        for (var attempt = 0; attempt < 15; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            using var arrived = await http.GetAsync($"mailbox/emails/by-message-id/{Uri.EscapeDataString(sent.MessageId)}", cancellationToken);
            if (arrived.IsSuccessStatusCode)
            {
                return await arrived.Content.ReadFromJsonAsync<EmailRowDto>(cancellationToken);
            }
        }

        return null;
    }

    public async Task<EmailRowDto?> RetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsync($"mailbox/emails/{id}/retry", null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EmailRowDto>(cancellationToken);
    }
}
