using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Notifications.Domain.Deliveries;

/// <summary>
/// One approved reply on its way to the customer's inbox. Queued when the reply is sent; an attempt
/// claims it before it talks to the mail server, so two attempts at once send one email. Each claim
/// is counted, and after <see cref="MaxAttempts"/> of them without a delivery it stays Failed. Its
/// key (run, ticket, text hash) is the reply's, so the same reply is delivered once.
/// </summary>
public sealed class Delivery : AggregateRoot<DeliveryId>
{
    /// <summary>How many times the mail server is tried before the delivery is given up.</summary>
    public const int MaxAttempts = 3;

    /// <summary>
    /// How long a claim is trusted. Longer than any attempt takes, so a claim older than this was
    /// left by a process that died while sending, and another attempt may take the delivery over.
    /// </summary>
    public static readonly TimeSpan ClaimTimeout = TimeSpan.FromMinutes(5);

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

    /// <summary>How many attempts claimed the delivery to try the mail server.</summary>
    public int Attempts { get; private set; }

    /// <summary>When the attempt in progress claimed it; null while no attempt has it.</summary>
    public DateTimeOffset? ClaimedAt { get; private set; }

    /// <summary>Why the last attempt failed; null once delivered.</summary>
    public string? LastError { get; private set; }

    public DateTimeOffset QueuedAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public static Delivery Queue(
        DeliveryId id,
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

    /// <summary>True when an attempt claimed it and never came back: its process died while sending.</summary>
    public bool IsAbandoned(DateTimeOffset now) =>
        Status == DeliveryStatus.Sending && ClaimedAt is { } claimed && now - claimed >= ClaimTimeout;

    /// <summary>
    /// An attempt takes the delivery before it talks to the mail server, and counts itself. Refused
    /// while another attempt has it, and once it is decided. An abandoned claim can be taken over;
    /// when the abandoned attempt was the last one allowed, the delivery is given up instead, so a
    /// process that keeps dying cannot send the same email without end.
    /// </summary>
    public Result Claim(DateTimeOffset now)
    {
        var abandoned = IsAbandoned(now);

        if (Status != DeliveryStatus.Queued && !abandoned)
            return Result.Failure(DeliveryErrors.NotQueued(Id, Status));

        if (abandoned && Attempts >= MaxAttempts)
        {
            GiveUp("The attempt was interrupted while sending.");
            return Result.Failure(DeliveryErrors.NotQueued(Id, Status));
        }

        Attempts++;
        Status = DeliveryStatus.Sending;
        ClaimedAt = now;

        return Result.Success();
    }

    /// <summary>The mail server took the email. Raises DeliveryDelivered.</summary>
    public Result MarkDelivered(DateTimeOffset deliveredAt)
    {
        if (Status != DeliveryStatus.Sending)
            return Result.Failure(DeliveryErrors.NotClaimed(Id, Status));

        Status = DeliveryStatus.Delivered;
        ClaimedAt = null;
        DeliveredAt = deliveredAt;
        LastError = null;
        RaiseDomainEvent(new DeliveryDeliveredDomainEvent(Id, RunId, TicketId, TextHash, deliveredAt));

        return Result.Success();
    }

    /// <summary>
    /// The attempt failed. The delivery goes back to Queued for another attempt until the last one,
    /// which leaves it Failed and raises DeliveryFailed.
    /// </summary>
    public Result RecordFailure(string error)
    {
        if (Status != DeliveryStatus.Sending)
            return Result.Failure(DeliveryErrors.NotClaimed(Id, Status));

        if (Attempts >= MaxAttempts)
        {
            GiveUp(error);
            return Result.Success();
        }

        Status = DeliveryStatus.Queued;
        ClaimedAt = null;
        LastError = error;

        return Result.Success();
    }

    private void GiveUp(string error)
    {
        Status = DeliveryStatus.Failed;
        ClaimedAt = null;
        LastError = error;
        RaiseDomainEvent(new DeliveryFailedDomainEvent(Id, RunId, TicketId, TextHash, error));
    }
}
