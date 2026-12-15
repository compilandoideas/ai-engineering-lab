namespace HitlSendReply.Modules.Replies.Domain.Runs;

/// <summary>Starting: the agent is drafting the first time. Failed: it could not start.</summary>
public enum RunStatus { Starting, AwaitingReview, Completed, Failed }
