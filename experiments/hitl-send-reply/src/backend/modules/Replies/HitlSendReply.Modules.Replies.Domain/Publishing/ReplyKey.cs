using HitlSendReply.Modules.Replies.Domain.Tickets;
using System.Security.Cryptography;
using System.Text;
using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Publishing;

/// <summary>
/// Idempotency key: ticket id + SHA-256 of the exact text. Also used to bind an approval
/// to the text a human (or the policy) actually saw.
/// </summary>
public sealed class ReplyKey : ValueObject
{
    private ReplyKey(TicketId ticketId, string textHash)
    {
        TicketId = ticketId;
        TextHash = textHash;
    }

    public TicketId TicketId { get; }

    public string TextHash { get; }

    public static ReplyKey For(TicketId ticketId, string text) =>
        new(ticketId, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));

    public override string ToString() => $"{TicketId}:{TextHash[..12]}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return TicketId;
        yield return TextHash;
    }
}
