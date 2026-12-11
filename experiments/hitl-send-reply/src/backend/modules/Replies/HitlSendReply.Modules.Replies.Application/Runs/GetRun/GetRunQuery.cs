using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Replies;

namespace HitlSendReply.Modules.Replies.Application.Runs.GetRun;

public sealed record GetRunQuery(string RunId) : IQuery<RunDto>;
