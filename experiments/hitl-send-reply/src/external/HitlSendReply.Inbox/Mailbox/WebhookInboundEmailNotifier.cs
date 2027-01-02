using System.Net.Http.Headers;
using System.Text.Json;
using System.Net.Http.Json;
using HitlSendReply.Contracts.Replies.InboundEmails;

namespace HitlSendReply.Inbox.Mailbox;

/// <summary>
/// POST /api/inbound-emails, like an email provider's inbound-parse webhook. Retries from the
/// standard resilience handler are safe: the API is idempotent by EmailId.
/// </summary>
public sealed class WebhookInboundEmailNotifier(HttpClient http, IConfiguration configuration) : IInboundEmailNotifier
{
    public async Task<InboundEmailResult> NotifyAsync(InboundEmail email, CancellationToken cancellationToken)
    {
        var request = new InboundEmailRequest(email.Id.ToString("n"), email.From, email.Subject, email.Body, email.ReceivedAt);
        // Serialized here, so the signature is of the exact bytes that are sent.
        var body = JsonSerializer.SerializeToUtf8Bytes(request, JsonSerializerOptions.Web);
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/inbound-emails")
        {
            Content = new ByteArrayContent(body) { Headers = { ContentType = new MediaTypeHeaderValue("application/json") } },
        };

        if (configuration[WebhookSignature.SecretKey] is { Length: > 0 } secret)
            message.Headers.Add(WebhookSignature.Header, WebhookSignature.Compute(secret, body));

        using var response = await http.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InboundEmailResult>(cancellationToken)
            ?? throw new InvalidOperationException("The inbound webhook returned no result.");
    }
}
