using HitlSendReply.Contracts;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReceiveInboundEmail;

/// <summary>An email that arrived for support. It becomes a run on its ticket.</summary>
public sealed record ReceiveInboundEmailCommand(string EmailId, string From, string Subject, string Body) : ICommand<InboundEmailResult>;
