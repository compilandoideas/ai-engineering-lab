using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Modules.Replies.Domain.Runs;

namespace HitlSendReply.Modules.Replies.Application.Runs.GetRun;

public sealed record GetRunQuery(RunId RunId) : IQuery<RunDto>;
