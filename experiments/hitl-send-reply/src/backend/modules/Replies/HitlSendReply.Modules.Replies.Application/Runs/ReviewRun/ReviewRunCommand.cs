using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs.ReviewRun;

/// <summary>A person's verdict on one pending review: approve, approve an edited text, or reject with a reason.</summary>
public sealed record ReviewRunCommand(
    RunId RunId,
    string CallId,
    bool Approved,
    string? Reason,
    string? EditedText,
    string? Reviewer)
    : ICommand;
