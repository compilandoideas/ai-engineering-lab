using HitlSendReply.Contracts.Mailbox;
using HitlSendReply.Inbox.Seeding;

namespace HitlSendReply.Inbox.Mailbox;

/// <summary>
/// The mailbox API of the Inbox service, which the Web forwards /mailbox to: the inbox is the email
/// provider's data, the agent only receives the webhook. Emails come in by SMTP: the poller reads
/// them from the mail server. The simulator's "write as a customer" is sent that same way.
/// </summary>
public static class MailboxEndpoints
{
    /// <summary>The name of the rate limit on sending as a customer.</summary>
    public const string SendRateLimit = "send-email";

    public static void MapMailboxEndpoints(this IEndpointRouteBuilder app)
    {
        var emails = app.MapGroup("/mailbox/emails");
        emails.MapGet("/", ListAsync);
        emails.MapPost("/", SendAsync).RequireRateLimiting(SendRateLimit);
        emails.MapGet("/{id:guid}", GetAsync);
        emails.MapPost("/{id:guid}/retry", RetryAsync);
    }

    private static async Task<EmailPageDto> ListAsync(MailboxService mailbox, CancellationToken cancellationToken,
        string? search = null, string? sort = null, bool desc = false, int page = 0, int pageSize = 10, MailFolder folder = MailFolder.All) =>
        await mailbox.ListAsync(new EmailQuery(search, sort, desc, Math.Max(page, 0), Math.Clamp(pageSize, 1, 100), folder), cancellationToken);

    // Not saved here: it goes to the mail server as a customer's email would, and comes back through the poller.
    private static async Task<IResult> SendAsync(SendCustomerEmailRequest email, DemoMailer mailer, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (OutgoingEmail.Problem(email) is { } problem)
            return TypedResults.Problem(problem, statusCode: StatusCodes.Status400BadRequest);

        await mailer.SendAsync(email.From.Trim(), email.Subject.Trim(), email.Body.Trim(), clock.GetUtcNow(), cancellationToken);
        return TypedResults.Accepted((string?)null);
    }

    private static async Task<IResult> GetAsync(Guid id, MailboxService mailbox, CancellationToken cancellationToken) =>
        await mailbox.GetAsync(id, cancellationToken) is { } row ? TypedResults.Ok(row) : TypedResults.NotFound();

    private static async Task<IResult> RetryAsync(Guid id, MailboxService mailbox, CancellationToken cancellationToken) =>
        await mailbox.HandOverAsync(id, cancellationToken) is { } row ? TypedResults.Ok(row) : TypedResults.NotFound();
}
