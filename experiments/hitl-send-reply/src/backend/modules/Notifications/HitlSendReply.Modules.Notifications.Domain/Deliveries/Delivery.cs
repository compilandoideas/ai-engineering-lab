using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>
/// One approved reply on its way to the customer's inbox. Queued when the reply is sent; each attempt
/// to hand it to the mail server is counted, and after <see cref="MaxAttempts"/> failed ones it stays
/// Failed. Its key (run, ticket, text hash) is the reply's, so the same reply is delivered once.
/// </summary>
public sealed class Delivery : AggregateRoot<Guid>
{
    /// <summary>How many times the mail server is tried before the delivery is given up.</summary>
    public const int MaxAttempts = 3;

    // For EF Core: a delivery is created through Queue and rebuilt from the database.
    private Delivery()
    {
    }

    public const string DefaultLanguage = "en";

    public string RunId { get; private set; } = "";

    public string TicketId { get; private set; } = "";

    public string TextHash { get; private set; } = "";

    public string Recipient { get; private set; } = "";

    public string Subject { get; private set; } = "";

    public string Body { get; private set; } = "";

    /// <summary>The customer's email the reply answers, quoted under it; empty when unknown.</summary>
    public string CustomerMessage { get; private set; } = "";

    /// <summary>The language the email is written in, as a lowercase code ("en", "es"); English when missing.</summary>
    public string Language { get; private set; } = DefaultLanguage;

    public DeliveryStatus Status { get; private set; } = DeliveryStatus.Queued;

    /// <summary>How many times the mail server was tried.</summary>
    public int Attempts { get; private set; }

    /// <summary>Why the last attempt failed; null once delivered.</summary>
    public string? LastError { get; private set; }

    public DateTimeOffset QueuedAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public static Delivery Queue(
        Guid id,
        string runId,
        string ticketId,
        string textHash,
        string recipient,
        string subject,
        string body,
        string? language,
        DateTimeOffset queuedAt,
        string? customerMessage = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ArgumentException.ThrowIfNullOrWhiteSpace(ticketId);
        ArgumentException.ThrowIfNullOrWhiteSpace(textHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

        return new Delivery
        {
            Id = id,
            RunId = runId,
            TicketId = ticketId,
            TextHash = textHash,
            Recipient = recipient,
            Subject = subject ?? "",
            Body = body ?? "",
            Language = string.IsNullOrWhiteSpace(language) ? DefaultLanguage : language.Trim().ToLowerInvariant(),
            QueuedAt = queuedAt,
            CustomerMessage = customerMessage?.Trim() ?? "",
        };
    }

    /// <summary>The mail server took the email. Raises DeliveryDelivered.</summary>
    public Result MarkDelivered(DateTimeOffset deliveredAt)
    {
        if (Status != DeliveryStatus.Queued)
        {
            return Result.Failure(DeliveryErrors.NotQueued(Id, Status));
        }

        Attempts++;
        Status = DeliveryStatus.Delivered;
        DeliveredAt = deliveredAt;
        LastError = null;
        RaiseDomainEvent(new DeliveryDeliveredDomainEvent(Id, RunId, TicketId, TextHash, deliveredAt));

        return Result.Success();
    }

    /// <summary>
    /// An attempt failed. The delivery stays Queued for another attempt until the last one, which
    /// leaves it Failed and raises DeliveryFailed.
    /// </summary>
    public Result RecordFailure(string error)
    {
        if (Status != DeliveryStatus.Queued)
        {
            return Result.Failure(DeliveryErrors.NotQueued(Id, Status));
        }

        Attempts++;
        LastError = error;
        if (Attempts >= MaxAttempts)
        {
            Status = DeliveryStatus.Failed;
            RaiseDomainEvent(new DeliveryFailedDomainEvent(Id, RunId, TicketId, TextHash, error));
        }

        return Result.Success();
    }
}
