using System.Text.Json.Serialization;

namespace HitlSendReply.Contracts.Replies.Runs;

/// <summary>Live: a real model drafts. Scenario: no model is configured and a designed case plays the agent.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RunMode>))]
public enum RunMode { Scenario, Live }
