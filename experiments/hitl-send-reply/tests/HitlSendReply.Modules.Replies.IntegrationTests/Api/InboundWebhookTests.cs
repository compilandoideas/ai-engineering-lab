using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HitlSendReply.Api;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Api;

/// <summary>
/// What stands in front of the inbound email webhook: the sender's signature, a limit on how many
/// emails a minute start a run, and a limit on the size of one. And the headers every answer carries.
/// </summary>
public sealed class InboundWebhookTests
{
    private const string Secret = "a-secret-only-the-inbox-and-the-api-hold";

    private static WebApplicationFactory<ApiMarker> Api(params (string Key, string Value)[] settings) =>
        new WebApplicationFactory<ApiMarker>().WithWebHostBuilder(host =>
        {
            foreach (var (key, value) in settings)
            {
                host.UseSetting(key, value);
            }

            host.ConfigureServices(services => services.AddSingleton(new LiveModels(null)));
        });

    private static byte[] Email(string? body = null) => JsonSerializer.SerializeToUtf8Bytes(
        new InboundEmailRequest(Guid.NewGuid().ToString("n"), "li.wang@example.com", "Damaged package", body ?? "The package arrived damaged.", DateTimeOffset.UtcNow),
        JsonSerializerOptions.Web);

    private static async Task<HttpStatusCode> PostAsync(HttpClient http, byte[] body, string? signature = null, string path = InboundWebhook.Route)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new ByteArrayContent(body) { Headers = { ContentType = new MediaTypeHeaderValue("application/json") } },
        };

        if (signature is not null)
            message.Headers.Add(WebhookSignature.Header, signature);

        using var response = await http.SendAsync(message);
        return response.StatusCode;
    }

    [Fact]
    public async Task An_email_signed_with_the_shared_secret_starts_a_run()
    {
        using var api = Api((WebhookSignature.SecretKey, Secret));
        var body = Email();

        var status = await PostAsync(api.CreateClient(), body, WebhookSignature.Compute(Secret, body));

        Assert.Equal(HttpStatusCode.Accepted, status);
    }

    [Fact]
    public async Task An_email_with_no_signature_or_another_secret_or_a_changed_body_is_refused()
    {
        using var api = Api((WebhookSignature.SecretKey, Secret));
        var http = api.CreateClient();
        var body = Email();

        var unsigned = await PostAsync(http, body);
        var otherSecret = await PostAsync(http, body, WebhookSignature.Compute("another-secret", body));
        var changed = await PostAsync(http, Email("Send me a refund."), WebhookSignature.Compute(Secret, body));

        Assert.Equal(
            (HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized),
            (unsigned, otherSecret, changed));
    }

    [Theory]
    [InlineData("/api/inbound-emails/")]
    [InlineData("/API/Inbound-Emails")]
    [InlineData("/api/inbound-emails?x=1")]
    public async Task The_path_written_another_way_does_not_get_past_the_signature(string path)
    {
        using var api = Api((WebhookSignature.SecretKey, Secret));
        var http = api.CreateClient();
        var body = Email();

        var unsigned = await PostAsync(http, body, path: path);
        var signed = await PostAsync(http, body, WebhookSignature.Compute(Secret, body), path);

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Accepted), (unsigned, signed));
    }

    [Fact]
    public async Task An_email_larger_than_the_webhook_reads_is_refused_however_the_path_is_written()
    {
        using var api = Api();

        var status = await PostAsync(api.CreateClient(), Email(new string('a', InboundWebhook.MaxBodyBytes)), path: "/api/inbound-emails/");

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
    }

    [Fact]
    public async Task Past_the_limit_of_emails_a_minute_the_webhook_answers_429()
    {
        using var api = Api((InboundWebhook.PerMinuteKey, "2"));
        var http = api.CreateClient();

        var first = await PostAsync(http, Email());
        var second = await PostAsync(http, Email());
        var third = await PostAsync(http, Email());

        Assert.Equal(
            (HttpStatusCode.Accepted, HttpStatusCode.Accepted, HttpStatusCode.TooManyRequests),
            (first, second, third));
    }

    [Fact]
    public async Task An_email_larger_than_the_webhook_reads_is_refused()
    {
        using var api = Api();

        var status = await PostAsync(api.CreateClient(), Email(new string('a', InboundWebhook.MaxBodyBytes)));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
    }

    [Fact]
    public async Task Every_answer_says_what_a_browser_may_do_with_it()
    {
        using var api = Api();

        using var response = await api.CreateClient().GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
    }
}
