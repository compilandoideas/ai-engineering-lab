using System.Diagnostics;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;

namespace HitlSendReply.Modules.Replies.Infrastructure.Scripted;

public sealed class FailingJudge(Exception error) : IReplyJudge
{
    public Task<JudgeSignal> EvaluateAsync(string draft, Ticket ticket, CancellationToken cancellationToken) =>
        Task.FromException<JudgeSignal>(error);
}
