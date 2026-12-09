using HitlSendReply.Contracts;

namespace HitlSendReply.Modules.Replies.Application.Runs.GetRun;

public sealed record GetRunQuery(string RunId) : IQuery<RunDto>;
