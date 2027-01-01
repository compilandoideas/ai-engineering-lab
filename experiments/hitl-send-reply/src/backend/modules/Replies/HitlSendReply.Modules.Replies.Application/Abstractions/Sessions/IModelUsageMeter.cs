using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;

/// <summary>Counts what one run asks of the models while the process drives it.</summary>
public interface IModelUsageMeter
{
    /// <summary>The count so far.</summary>
    ModelUsage Snapshot();
}
