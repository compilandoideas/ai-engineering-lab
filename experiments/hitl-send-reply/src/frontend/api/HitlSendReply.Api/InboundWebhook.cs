using System.Threading.RateLimiting;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Presentation.Runs;
using Microsoft.AspNetCore.RateLimiting;

namespace HitlSendReply.Api;

/// <summary>
/// What stands in front of the inbound email webhook, the one route another system calls: a limit
/// on how many emails a minute start a run, a limit on the size of one, and the sender's signature.
/// </summary>
public static partial class InboundWebhook
{
    public const string Route = "/api/inbound-emails";

    /// <summary>The name of the rate limit the route asks for.</summary>
    public const string RateLimit = "inbound-emails";

    public const string PerMinuteKey = "RateLimits:InboundEmailsPerMinute";

    public const int DefaultPerMinute = 120;

    /// <summary>The largest body the webhook reads, in bytes. The agent reads far less of an email.</summary>
    public const int MaxBodyBytes = 256 * 1024;

    /// <summary>
    /// Every email can start a run, and a run costs model calls: past the limit the webhook answers
    /// 429 and the sender keeps the email to hand it over later.
    /// </summary>
    public static IServiceCollection AddInboundWebhookLimit(this IServiceCollection services, IConfiguration configuration) =>
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddFixedWindowLimiter(RateLimit, window =>
            {
                window.PermitLimit = configuration.GetValue(PerMinuteKey, DefaultPerMinute);
                window.Window = TimeSpan.FromMinutes(1);
                window.QueueLimit = 0;
            });
        });

    /// <summary>
    /// Checks each call to the webhook before it is read as an email: its size, then its signature
    /// when a secret is configured. Without a secret the webhook takes any caller, and says so once.
    /// Goes after UseRouting: it needs to know which route the request reached.
    /// </summary>
    public static WebApplication UseInboundWebhookGuard(this WebApplication app)
    {
        var secret = app.Configuration[WebhookSignature.SecretKey];
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(InboundWebhook).FullName!);

        if (string.IsNullOrWhiteSpace(secret))
            LogUnsigned(logger);

        // Decided by the route the request was matched to, not by comparing the path: a path written
        // another way that still reaches the route ("/api/inbound-emails/") is checked like any other.
        app.UseWhen(
            context => context.GetEndpoint()?.Metadata.GetMetadata<SignedWebhook>() is not null,
            webhook => webhook.Use(async (context, next) =>
            {
                if (await ReadBodyAsync(context.Request) is not { } body)
                {
                    context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    return;
                }

                if (!string.IsNullOrWhiteSpace(secret) && !WebhookSignature.Matches(secret, body, context.Request.Headers[WebhookSignature.Header]))
                {
                    LogRefused(logger);
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                await next(context);
            }));

        return app;
    }

    // Reads the body whole, up to the limit, and leaves it where the endpoint can read it again.
    // Null when it is larger than the limit.
    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request)
    {
        if (request.ContentLength > MaxBodyBytes)
            return null;

        request.EnableBuffering(MaxBodyBytes);
        using var body = new MemoryStream();
        var buffer = new byte[8192];
        int read;

        while ((read = await request.Body.ReadAsync(buffer, request.HttpContext.RequestAborted)) > 0)
        {
            if (body.Length + read > MaxBodyBytes)
                return null;

            body.Write(buffer, 0, read);
        }

        request.Body.Position = 0;

        return body.ToArray();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No Webhook:Secret is configured: the inbound email webhook takes unsigned calls")]
    private static partial void LogUnsigned(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "An inbound email was refused: its signature is missing or does not match")]
    private static partial void LogRefused(ILogger logger);
}
