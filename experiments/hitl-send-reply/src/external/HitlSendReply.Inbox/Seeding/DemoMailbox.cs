using HitlSendReply.Contracts.Demo;
using HitlSendReply.Inbox.Mailbox;
using Microsoft.EntityFrameworkCore;

namespace HitlSendReply.Inbox.Seeding;

/// <summary>
/// Back to the demo inbox: every email and reply is removed, here and in the mail server, and the
/// demo emails are sent again as on a first start. Mapped only in development, and it asks for its
/// header, so a page on another site cannot call it.
/// </summary>
public static class DemoMailbox
{
    /// <summary>The HTTP client that reaches the mail server's API.</summary>
    public const string MailServerClient = "mail-server";

    public static void MapDemoMailboxEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPost($"/{DemoReset.MailboxRoute}", ResetAsync);

    private static async Task<IResult> ResetAsync(
        HttpRequest request,
        MailboxDbContext db,
        IHttpClientFactory clients,
        DemoMailboxSeeder seeder,
        IHostApplicationLifetime lifetime,
        CancellationToken cancellationToken)
    {
        if (request.Headers[DemoReset.Header] != DemoReset.HeaderValue)
            return TypedResults.BadRequest();

        await db.Replies.ExecuteDeleteAsync(cancellationToken);
        await db.Emails.ExecuteDeleteAsync(cancellationToken);

        // Mailpit: DELETE /api/v1/messages with no ids removes every message.
        using var mailServer = clients.CreateClient(MailServerClient);
        using var deleted = await mailServer.DeleteAsync("api/v1/messages", cancellationToken);
        deleted.EnsureSuccessStatusCode();

        // The demo emails take a while to be sent and handed over: not waited for.
        _ = seeder.SeedAgainAsync(lifetime.ApplicationStopping);
        return TypedResults.NoContent();
    }
}
