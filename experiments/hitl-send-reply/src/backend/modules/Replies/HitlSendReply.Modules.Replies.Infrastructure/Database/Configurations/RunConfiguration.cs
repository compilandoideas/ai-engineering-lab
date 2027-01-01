using System.Text.Json;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Configurations;

/// <summary>
/// The Run aggregate in one row. What waits for a person and what reached the customer are the run's
/// own copies, kept as JSON: the reply gateway keeps its deliveries in a table of its own.
/// </summary>
internal sealed class RunConfiguration : IEntityTypeConfiguration<Run>
{
    public void Configure(EntityTypeBuilder<Run> builder)
    {
        builder.ToTable("runs");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasMaxLength(64);
        builder.Property(r => r.TicketId).HasMaxLength(20);
        builder.Property(r => r.Subject).HasMaxLength(500);
        builder.Ignore(r => r.ReplySubject);
        builder.Property(r => r.Mode).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Language).HasConversion<string>().HasMaxLength(2);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(r => r.DomainEvents);
        builder.Ignore(r => r.Usage);
        builder.Ignore(r => r.Provenance);
        builder.Property(r => r.AgentModel).HasMaxLength(100);
        builder.Property(r => r.JudgeModel).HasMaxLength(100);
        builder.Property(r => r.PromptVersion).HasMaxLength(20);
        // Postgres changes xmin on every write: a save that read an older one is refused.
        builder.Property(r => r.Version).IsRowVersion();

        builder.Property(r => r.PendingReviews)
            .HasColumnType("jsonb")
            .HasConversion(Json<ApprovalPrompt, PendingReviewJson>(PendingReviewJson.From, p => p.ToDomain()), SameItems<ApprovalPrompt>());
        builder.Property(r => r.Sent)
            .HasColumnType("jsonb")
            .HasConversion(Json<SentReply, SentReplyJson>(SentReplyJson.From, s => s.ToDomain()), SameItems<SentReply>());
    }

    // A list of value objects as a JSON array, through plain records: the domain types keep their
    // private constructors and know nothing about storage.
    private static ValueConverter<IReadOnlyList<T>, string> Json<T, TJson>(Func<T, TJson> toJson, Func<TJson, T> fromJson) =>
        new(
            list => JsonSerializer.Serialize(list.Select(toJson).ToList(), (JsonSerializerOptions?)null),
            json => JsonSerializer.Deserialize<List<TJson>>(json, (JsonSerializerOptions?)null)!.Select(fromJson).ToList());

    // Value objects compare by value, so two lists with the same items are the same column value.
    private static ValueComparer<IReadOnlyList<T>> SameItems<T>()
        where T : notnull =>
        new(
            (left, right) => left!.SequenceEqual(right!),
            list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode())),
            list => list.ToList());

    private sealed record PendingReviewJson(
        string CallId,
        string TicketId,
        string Recipient,
        string Channel,
        string Text,
        string Outcome,
        string Stage,
        string Reason)
    {
        public static PendingReviewJson From(ApprovalPrompt prompt) =>
            new(
                prompt.CallId,
                prompt.TicketId.Value,
                prompt.Recipient,
                prompt.Channel.ToString(),
                prompt.Text,
                prompt.Decision.Outcome.ToString(),
                prompt.Decision.Stage.ToString(),
                prompt.Decision.Reason);

        public ApprovalPrompt ToDomain() =>
            ApprovalPrompt.Create(CallId, new TicketId(TicketId), Recipient, Enum.Parse<Channel>(Channel), Text, Decision());

        private PolicyDecision Decision() => Enum.Parse<PolicyOutcome>(Outcome) switch
        {
            PolicyOutcome.Block => PolicyDecision.Block(Enum.Parse<PolicyStage>(Stage), Reason),
            PolicyOutcome.AutoSend => PolicyDecision.Auto(Reason),
            _ => PolicyDecision.Human(Enum.Parse<PolicyStage>(Stage), Reason),
        };
    }

    private sealed record SentReplyJson(
        string TicketId,
        string Recipient,
        string Channel,
        string Text,
        DateTimeOffset SentAt,
        string? Delivery,
        string? DeliveryError)
    {
        public static SentReplyJson From(SentReply sent) =>
            new(
                sent.Key.TicketId.Value,
                sent.Recipient,
                sent.Channel.ToString(),
                sent.Text,
                sent.SentAt,
                sent.Delivery.ToString(),
                sent.DeliveryError);

        // Runs saved before delivery was tracked have no status: Queued, as a reply just sent.
        public SentReply ToDomain() =>
            SentReply.Restore(
                ReplyKey.For(new TicketId(TicketId), Text),
                Recipient,
                Enum.Parse<Channel>(Channel),
                Text,
                SentAt,
                Delivery is null ? DeliveryStatus.Queued : Enum.Parse<DeliveryStatus>(Delivery),
                DeliveryError);
    }
}
