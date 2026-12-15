using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Runs;

/// <summary>What each email id produced, kept for the life of the process.</summary>
public sealed class InMemoryInboundEmailLog : IInboundEmailLog
{
    private readonly Dictionary<string, InboundEmailResult> _handled = [];

    // One gate: "first delivery wins" is exact, and registering only adds the run (the agent starts in the background).
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<(InboundEmailResult Result, bool Duplicate)> GetOrRegisterAsync(
        string emailId,
        Func<Task<InboundEmailResult>> register,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_handled.TryGetValue(emailId, out var first))
            {
                return (first, true);
            }

            return (_handled[emailId] = await register(), false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
