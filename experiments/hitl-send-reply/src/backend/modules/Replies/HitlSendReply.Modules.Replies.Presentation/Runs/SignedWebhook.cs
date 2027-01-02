namespace HitlSendReply.Modules.Replies.Presentation.Runs;

/// <summary>
/// Marks a route another system calls: the host checks the caller's signature, and the size of
/// what it sends, before the route reads anything. The host looks for this mark on the route the
/// request was matched to, so whatever way of writing the path reaches the route is checked too.
/// </summary>
public sealed class SignedWebhook;
