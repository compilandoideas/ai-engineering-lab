using HitlSendReply.Common.Application.Behaviors;
using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Common;

/// <summary>
/// A save refused because someone else saved first is the caller's to retry, not a server failure:
/// the handler answers a conflict (409). Any other exception still leaves as a failure of the server.
/// </summary>
public class ExceptionHandlingDecoratorTests
{
    private sealed record Change : ICommand;

    private sealed record Read : ICommand<string>;

    private sealed class Throwing(Exception exception) : ICommandHandler<Change>, ICommandHandler<Read, string>
    {
        public Task<Result> Handle(Change command, CancellationToken cancellationToken) => throw exception;

        Task<Result<string>> ICommandHandler<Read, string>.Handle(Read command, CancellationToken cancellationToken) => throw exception;
    }

    [Fact]
    public async Task A_refused_save_is_a_conflict_for_the_caller()
    {
        var inner = new Throwing(new ConcurrencyConflictException("Order A-1042"));
        var plain = new ExceptionHandlingDecorator.CommandHandler<Change>(
            inner, NullLogger<ExceptionHandlingDecorator.CommandHandler<Change>>.Instance);
        var withValue = new ExceptionHandlingDecorator.CommandHandlerT<Read, string>(
            inner, NullLogger<ExceptionHandlingDecorator.CommandHandlerT<Read, string>>.Instance);

        var result = await plain.Handle(new Change(), CancellationToken.None);
        var valued = await withValue.Handle(new Read(), CancellationToken.None);

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(ErrorType.Conflict, valued.Error.Type);
        Assert.Contains("Order A-1042", result.Error.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Any_other_exception_is_still_a_failure_of_the_server()
    {
        var handler = new ExceptionHandlingDecorator.CommandHandler<Change>(
            new Throwing(new InvalidOperationException("boom")),
            NullLogger<ExceptionHandlingDecorator.CommandHandler<Change>>.Instance);

        await Assert.ThrowsAsync<HitlSendReplyException>(() => handler.Handle(new Change(), CancellationToken.None));
    }
}
