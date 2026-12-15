using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Sessions;

/// <summary>
/// What one run is given when its scope opens: the ticket language, the judge and the clock. Set
/// by <see cref="Pipeline"/> before anything in the scope is resolved.
/// </summary>
public sealed class RunContext
{
    public Language Language { get; set; } = Language.En;

    public IReplyJudge? Judge { get; set; }

    public TimeSpan JudgeTimeout { get; set; } = TimeSpan.FromSeconds(20);

    public string? AuditPath { get; set; }

    public TimeProvider Clock { get; set; } = TimeProvider.System;
}
