using HitlSendReply.Contracts.Mailbox;
using MimeKit;

namespace HitlSendReply.Web.Mailbox;

/// <summary>
/// POST /mailbox/emails: the one mailbox call the Web answers itself (the rest go to the Inbox
/// service). It sends the email by SMTP and answers 202 with its Message-ID; the email is in the
/// inbox once the Inbox service has polled it.
/// </summary>
public static class ComposeEndpoint
{
    public static void MapComposeEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/mailbox/emails", SendAsync);

    private static async Task<IResult> SendAsync(ComposeEmailRequest request, CustomerMailer mailer, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.From) || string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Body))
        {
            return TypedResults.Problem("from, subject and body are required.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (!MailboxAddress.TryParse(request.From.Trim(), out _))
        {
            return TypedResults.Problem("from is not an email address.", statusCode: StatusCodes.Status400BadRequest);
        }

        var messageId = await mailer.SendAsync(request, cancellationToken);
        return TypedResults.Accepted($"/mailbox/emails/by-message-id/{Uri.EscapeDataString(messageId)}", new ComposedEmailDto(messageId));
    }
}
