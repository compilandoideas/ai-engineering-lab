using HitlSendReply.Contracts.Mailbox;
using MimeKit;

namespace HitlSendReply.Inbox.Mailbox;

/// <summary>
/// What the simulator may send as a customer: one sender address, a one-line subject and a text
/// body. The recipient is never the caller's to choose: it is the support inbox.
/// </summary>
public static class OutgoingEmail
{
    public const int MaxSubject = 200;
    public const int MaxBody = 5000;

    /// <summary>Why the email cannot be sent, or null when it can.</summary>
    public static string? Problem(SendCustomerEmailRequest email)
    {
        var from = email.From?.Trim() ?? "";
        if (from.Length is 0 or > 254 || from.Any(char.IsControl) || !MailboxAddress.TryParse(from, out var parsed)
            || !string.Equals(parsed.Address, from, StringComparison.Ordinal) || !from.Contains('@', StringComparison.Ordinal))
        {
            return "The sender must be one email address.";
        }

        var subject = email.Subject?.Trim() ?? "";
        if (subject.Length is 0 or > MaxSubject || subject.Any(char.IsControl))
        {
            return $"The subject must be one line of at most {MaxSubject} characters.";
        }

        var body = email.Body?.Trim() ?? "";
        if (body.Length is 0 or > MaxBody)
        {
            return $"The message must have text, at most {MaxBody} characters.";
        }

        return null;
    }
}
