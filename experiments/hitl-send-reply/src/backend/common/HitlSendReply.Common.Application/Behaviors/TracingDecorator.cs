using System.Diagnostics;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;

namespace HitlSendReply.Common.Application.Behaviors;

/// <summary>
/// One span per command and per query, the outermost decorator: how long each use case took and how
/// it ended, next to the HTTP request or the event that caused it. A failed result marks the span
/// as an error with the error's code, never its description (it may quote what a customer wrote).
/// </summary>
public static class ApplicationTelemetry
{
    /// <summary>The source every host listens to (ServiceDefaults adds "HitlSendReply.*").</summary>
    public const string SourceName = "HitlSendReply.Application";

    internal static readonly ActivitySource Source = new(SourceName);

    internal static Activity? Start(string kind, Type request)
    {
        var activity = Source.StartActivity($"{kind} {request.Name}");
        activity?.SetTag("request.kind", kind);
        activity?.SetTag("request.name", request.Name);
        activity?.SetTag("request.module", ModuleOf(request));

        return activity;
    }

    internal static void End(Activity? activity, Result result)
    {
        if (activity is null)
            return;

        if (result.IsSuccess)
        {
            activity.SetStatus(ActivityStatusCode.Ok);
            return;
        }

        activity.SetTag("error.code", result.Error.Code);
        activity.SetStatus(ActivityStatusCode.Error, result.Error.Code);
    }

    internal static void Fail(Activity? activity, Exception exception)
    {
        activity?.SetTag("error.type", exception.GetType().Name);
        activity?.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
    }

    // HitlSendReply.Modules.Orders.Application.Orders.CreateOrder.CreateOrderCommand: "Orders".
    private static string ModuleOf(Type request)
    {
        var parts = (request.Namespace ?? "").Split('.');
        var modules = Array.IndexOf(parts, "Modules");

        return modules >= 0 && modules + 1 < parts.Length ? parts[modules + 1] : "";
    }
}

internal static class TracingDecorator
{
    internal sealed class CommandHandler<TCommand>(ICommandHandler<TCommand> innerHandler) : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> Handle(TCommand command, CancellationToken cancellationToken)
        {
            using var activity = ApplicationTelemetry.Start("command", typeof(TCommand));

            try
            {
                var result = await innerHandler.Handle(command, cancellationToken);
                ApplicationTelemetry.End(activity, result);

                return result;
            }
            catch (Exception exception)
            {
                ApplicationTelemetry.Fail(activity, exception);
                throw;
            }
        }
    }

    internal sealed class CommandHandlerT<TCommand, TResponse>(ICommandHandler<TCommand, TResponse> innerHandler)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken)
        {
            using var activity = ApplicationTelemetry.Start("command", typeof(TCommand));

            try
            {
                var result = await innerHandler.Handle(command, cancellationToken);
                ApplicationTelemetry.End(activity, result);

                return result;
            }
            catch (Exception exception)
            {
                ApplicationTelemetry.Fail(activity, exception);
                throw;
            }
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(IQueryHandler<TQuery, TResponse> innerHandler)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> Handle(TQuery query, CancellationToken cancellationToken)
        {
            using var activity = ApplicationTelemetry.Start("query", typeof(TQuery));

            try
            {
                var result = await innerHandler.Handle(query, cancellationToken);
                ApplicationTelemetry.End(activity, result);

                return result;
            }
            catch (Exception exception)
            {
                ApplicationTelemetry.Fail(activity, exception);
                throw;
            }
        }
    }
}
