using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Replies.Application.Abstractions.Agent;

/// <summary>
/// The reviewer's edited text broke a deterministic rule: nothing was sent and the review stays
/// pending. Thrown by <see cref="IReplyAgent.ResumeAsync"/>; carries the error the reviewer sees.
/// </summary>
public sealed class EditRefusedException(Error error) : InvalidOperationException(error.Description)
{
    public Error Error { get; } = error;
}
