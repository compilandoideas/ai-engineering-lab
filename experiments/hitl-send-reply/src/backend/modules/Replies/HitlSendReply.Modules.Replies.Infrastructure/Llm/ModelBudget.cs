using HitlSendReply.Modules.Replies.Application.Abstractions.Agent;

namespace HitlSendReply.Modules.Replies.Infrastructure.Llm;

/// <summary>
/// The most one run may ask of the models, agent and judge together. A run that reaches either
/// limit gets no further call: an agent that loops, or a ticket that makes it loop, stops costing.
/// Zero or less means no limit.
/// </summary>
public sealed record ModelBudget(
    int MaxCalls,
    long MaxTokens)
{
    public static readonly ModelBudget Unlimited = new(0, 0);
}

/// <summary>A run asked for another call to a model after it had spent its budget.</summary>
public sealed class ModelBudgetExceededException(string message) : InvalidOperationException(message), IShownFailure;
