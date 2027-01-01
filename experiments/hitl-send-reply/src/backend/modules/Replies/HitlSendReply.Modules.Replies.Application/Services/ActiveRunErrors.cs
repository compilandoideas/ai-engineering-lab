using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Services;

/// <summary>Errors about the process, not the run: the run exists but this process is not driving it.</summary>
public static class ActiveRunErrors
{
    public static Error NotActive(RunId runId) =>
        Error.Conflict("Runs.NotActive", $"Run '{runId}' is not active in this process: its agent session is gone.");
}
