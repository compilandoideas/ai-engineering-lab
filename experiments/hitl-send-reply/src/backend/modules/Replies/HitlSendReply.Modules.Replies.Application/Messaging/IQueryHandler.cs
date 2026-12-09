using HitlSendReply.Modules.Replies.Domain;

namespace HitlSendReply.Modules.Replies.Application.Messaging;

public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken);
}
