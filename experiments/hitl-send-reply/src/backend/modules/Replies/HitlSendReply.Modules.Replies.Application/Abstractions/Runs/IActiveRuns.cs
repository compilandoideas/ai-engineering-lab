using HitlSendReply.Modules.Replies.Application.Services;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Runs;

/// <summary>
/// The runs this process is driving, by run id. Not a repository: an agent session cannot be saved,
/// so a run whose process ended keeps its state in <see cref="Domain.Abstractions.Repositories.IRunRepository"/> but can
/// no longer be resumed.
/// </summary>
public interface IActiveRuns
{
    void Add(RunId runId, ActiveRun active);

    ActiveRun? Find(RunId runId);
}
