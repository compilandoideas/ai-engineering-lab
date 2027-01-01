using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using Microsoft.Extensions.Logging;

namespace HitlSendReply.Common.Application.Behaviors;

internal static class ExceptionHandlingDecorator
{
    // Not a failure of the server: the caller read a state that is no longer the saved one.
    private static Error Conflict(ConcurrencyConflictException conflict) =>
        Error.Conflict("General.ConcurrencyConflict", $"{conflict.Message} Read it again and retry.");

    internal sealed class CommandHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler,
        ILogger<CommandHandler<TCommand>> logger)
        : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            catch (ConcurrencyConflictException conflict)
            {
                return Result.Failure(Conflict(conflict));
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled exception for {CommandName}", typeof(TCommand).Name);

                throw new HitlSendReplyException(typeof(TCommand).Name, innerException: exception);
            }
        }
    }

    internal sealed class CommandHandlerT<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        ILogger<CommandHandlerT<TCommand, TResponse>> logger)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(command, cancellationToken);
            }
            catch (ConcurrencyConflictException conflict)
            {
                return Result.Failure<TResponse>(Conflict(conflict));
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled exception for {RequestName}", typeof(TCommand).Name);

                throw new HitlSendReplyException(typeof(TCommand).Name, innerException: exception);
            }
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        ILogger<QueryHandler<TQuery, TResponse>> logger)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken)
        {
            try
            {
                return await innerHandler.Handle(query, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Unhandled exception for {RequestName}", typeof(TQuery).Name);

                throw new HitlSendReplyException(typeof(TQuery).Name, innerException: exception);
            }
        }
    }
}
