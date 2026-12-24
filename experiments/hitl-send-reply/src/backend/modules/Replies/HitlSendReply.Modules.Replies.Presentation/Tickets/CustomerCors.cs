namespace HitlSendReply.Modules.Replies.Presentation.Tickets;

/// <summary>
/// The CORS policy of the route the customer's mail client reads its ticket from. The host defines
/// it with the one origin that client is served from; without that origin nothing is allowed.
/// </summary>
public static class CustomerCors
{
    public const string Policy = "customer-mail-client";

    /// <summary>The configuration key with the origin of the customer's mail client.</summary>
    public const string OriginKey = "Customer:Origin";
}
