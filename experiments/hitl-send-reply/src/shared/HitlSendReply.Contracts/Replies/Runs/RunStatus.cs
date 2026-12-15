using System.Text.Json.Serialization;

namespace HitlSendReply.Contracts.Replies.Runs;

[JsonConverter(typeof(JsonStringEnumConverter<RunStatus>))]
public enum RunStatus { AwaitingReview, Completed, Starting, Failed }
