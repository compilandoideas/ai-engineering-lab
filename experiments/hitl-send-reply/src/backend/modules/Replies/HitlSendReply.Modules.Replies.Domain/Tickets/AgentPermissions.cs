using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Domain.Tickets;

/// <summary>Which channels an agent may reply on. Deterministic, owned by the application.</summary>
public sealed class AgentPermissions : ValueObject
{
    private readonly IReadOnlyDictionary<string, IReadOnlySet<Channel>> _allowed;

    private AgentPermissions(IReadOnlyDictionary<string, IReadOnlySet<Channel>> allowed) => _allowed = allowed;

    public bool CanReply(string agentName, Channel channel) =>
        _allowed.TryGetValue(agentName, out var channels) && channels.Contains(channel);

    public static AgentPermissions EmailOnly(string agentName) =>
        new(new Dictionary<string, IReadOnlySet<Channel>> { [agentName] = new HashSet<Channel> { Channel.Email } });

    protected override IEnumerable<object?> GetEqualityComponents() =>
        _allowed
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .SelectMany(entry => entry.Value.Order().Select(channel => (object?)$"{entry.Key}:{channel}"));
}
