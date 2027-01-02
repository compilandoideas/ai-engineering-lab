using System.Security.Cryptography;
using System.Text;

namespace HitlSendReply.Contracts.Replies.InboundEmails;

/// <summary>
/// How the inbound email webhook knows who calls it: the sender signs the exact body it sends with
/// a secret both sides hold (HMAC-SHA256) and puts the signature in a header, as email providers do.
/// A body changed on the way, or sent by someone without the secret, does not match.
/// </summary>
public static class WebhookSignature
{
    public const string Header = "X-Webhook-Signature";

    /// <summary>The configuration key of the shared secret, on both sides.</summary>
    public const string SecretKey = "Webhook:Secret";

    private const string Prefix = "sha256=";

    public static string Compute(string secret, ReadOnlySpan<byte> body) =>
        Prefix + Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));

    /// <summary>Compared in constant time: how long it takes says nothing about how close a guess was.</summary>
    public static bool Matches(string secret, ReadOnlySpan<byte> body, string? signature) =>
        signature is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Compute(secret, body)), Encoding.UTF8.GetBytes(signature));
}
