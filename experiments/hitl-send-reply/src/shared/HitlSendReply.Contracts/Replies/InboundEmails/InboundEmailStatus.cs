using System.Text.Json.Serialization;

namespace HitlSendReply.Contracts.Replies.InboundEmails;

[JsonConverter(typeof(JsonStringEnumConverter<InboundEmailStatus>))]
public enum InboundEmailStatus { Started, Unmatched, Duplicate }
