using MailKit;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using HitlSendReply.Inbox.Ingestion;
using HitlSendReply.Inbox.IntegrationTests.Fakes;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Xunit;

namespace HitlSendReply.Inbox.IntegrationTests.Ingestion;

/// <summary>
/// The Mailpit adapter against a real Mailpit (the image Aspire runs): what a customer sends by SMTP
/// is listed as unread, read whole, and gone from the list once marked read.
/// </summary>
public sealed class MailpitMailboxSourceTests : IAsyncLifetime
{
    private const int Smtp = 1025;
    private const int Http = 8025;

    private readonly IContainer _mailpit = new ContainerBuilder(
            Environment.GetEnvironmentVariable("TESTCONTAINERS_MAILPIT_IMAGE") ?? "docker.io/axllent/mailpit:v1.31.2")
        .WithPortBinding(Smtp, assignRandomHostPort: true)
        .WithPortBinding(Http, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(Http).ForPath("/livez")))
        .Build();

    private HttpClient? _http;

    public async Task InitializeAsync()
    {
        if (new DockerFactAttribute().Skip is null)
        {
            await _mailpit.StartAsync();
            _http = new HttpClient { BaseAddress = new Uri($"http://{_mailpit.Hostname}:{_mailpit.GetMappedPublicPort(Http)}") };
        }
    }

    public async Task DisposeAsync()
    {
        _http?.Dispose();

        if (new DockerFactAttribute().Skip is null)
            await _mailpit.DisposeAsync();
    }

    private MailpitMailboxSource Source() => new(_http!);

    private async Task<string> SendAsync(string from, string to, string subject, string body)
    {
        var message = new MimeMessage { Subject = subject, Body = new TextPart("plain") { Text = body } };
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(to));
        message.Date = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

        using var client = new SmtpClient();
        await client.ConnectAsync(_mailpit.Hostname, _mailpit.GetMappedPublicPort(Smtp), SecureSocketOptions.None);
        await client.SendAsync(new SendRequest(message));
        await client.DisconnectAsync(quit: true);
        return message.MessageId!;
    }

    [DockerFact]
    public async Task What_a_customer_sends_to_support_is_listed_read_whole_and_gone_once_marked()
    {
        var messageId = await SendAsync("ana.perez@example.com", "support@example.com", "¿Dónde está mi pedido?", "Hola,\nel pedido A-1042.\n");
        await SendAsync("support@example.com", "li.wang@example.com", "Re: Package", "A reply the agent sent.");

        var unread = Assert.Single(await Source().ListUnreadAsync("support@example.com", CancellationToken.None));
        Assert.Equal(messageId, unread.MessageId);

        var message = await Source().ReadAsync(unread.SourceId, CancellationToken.None);
        Assert.Equal(("ana.perez@example.com", "¿Dónde está mi pedido?", "Hola,\nel pedido A-1042."),
            (message.From, message.Subject, message.Body));
        Assert.Equal(["support@example.com"], message.To);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero), message.SentAt);

        await Source().MarkReadAsync(unread.SourceId, CancellationToken.None);
        Assert.Empty(await Source().ListUnreadAsync("support@example.com", CancellationToken.None));
    }

    [DockerFact]
    public async Task Unread_messages_come_oldest_first()
    {
        var first = await SendAsync("ana.perez@example.com", "support@example.com", "First", "1");
        var second = await SendAsync("li.wang@example.com", "support@example.com", "Second", "2");

        var unread = await Source().ListUnreadAsync("support@example.com", CancellationToken.None);

        Assert.Equal([first, second], unread.Select(u => u.MessageId));
    }
}
