namespace HitlSendReply.Modules.Replies.Application.Abstractions.Agent;

/// <summary>
/// Marks a failure whose message was written for the person who reads the run: it names no host,
/// no key and nothing the provider answered.
/// </summary>
public interface IShownFailure;

/// <summary>
/// What a run says about why its agent broke. The run is read by reviewers and stored, so it gets a
/// fixed sentence per kind of failure; the exception itself, with whatever the provider or the
/// database put in its message, goes to the server log only.
/// </summary>
public static class RunFailure
{
    public const string TimedOut = "The model did not answer in time.";

    public const string Unreachable = "The model could not be reached.";

    public const string Unknown = "The agent failed. The details are in the server log.";

    public static string Describe(Exception failure) => failure switch
    {
        IShownFailure => failure.Message,
        OperationCanceledException or TimeoutException => TimedOut,
        HttpRequestException => Unreachable,
        _ => Unknown,
    };
}
