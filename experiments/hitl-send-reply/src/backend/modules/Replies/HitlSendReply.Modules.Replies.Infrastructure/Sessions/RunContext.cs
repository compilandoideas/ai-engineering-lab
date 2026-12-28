using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;

namespace HitlSendReply.Modules.Replies.Infrastructure.Sessions;

/// <summary>
/// What one run is given when its scope opens: the ticket language, the judge and the clock. Set
/// by <see cref="Pipeline"/> before anything in the scope is resolved.
/// </summary>
public sealed class RunContext
{
    /// <summary>The run's id: the stores keep this run's rows under it.</summary>
    public RunId RunId { get; set; } = RunId.New();

    public Language Language { get; set; } = Language.En;

    public IReplyJudge? Judge { get; set; }

    public TimeSpan JudgeTimeout { get; set; } = TimeSpan.FromSeconds(20);

    public string? AuditPath { get; set; }

    public TimeProvider Clock { get; set; } = TimeProvider.System;
}
