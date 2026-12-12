using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Application.Abstractions;

/// <summary>A reply that was delivered.</summary>
public sealed record SentReply(ReplyKey Key, string Recipient, Channel Channel, string Text, DateTimeOffset SentAt);
