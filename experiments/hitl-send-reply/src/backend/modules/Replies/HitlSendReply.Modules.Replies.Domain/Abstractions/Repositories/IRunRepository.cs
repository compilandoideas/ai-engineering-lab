using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;

/// <summary>Where runs are kept. In memory today; a database would add a unit of work to save changes.</summary>
public interface IRunRepository
{
    Run? Find(string runId);

    void Add(Run run);
}
