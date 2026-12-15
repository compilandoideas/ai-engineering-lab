using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>What each email id produced, kept for the life of the process.</summary>
public sealed class InMemoryInboundEmailLog : IInboundEmailLog
{
    private readonly Dictionary<string, InboundEmailResult> _handled = [];

    // One lock: registering is quick and synchronous, so "first delivery wins" is exact.
    private readonly Lock _gate = new();

    public InboundEmailResult GetOrRegister(string emailId, Func<InboundEmailResult> register, out bool duplicate)
    {
        lock (_gate)
        {
            if (_handled.TryGetValue(emailId, out var first))
            {
                duplicate = true;
                return first;
            }

            duplicate = false;
            return _handled[emailId] = register();
        }
    }
}
