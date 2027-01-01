namespace HitlSendReply.Common.Application.Exceptions;

/// <summary>
/// A save was refused because what it read had been saved by someone else in between. Thrown by the
/// repositories; a handler's caller gets it as a conflict (409), and a retry reads the new state.
/// </summary>
public sealed class ConcurrencyConflictException(string what, Exception? innerException = null)
    : Exception($"{what} was changed by someone else since it was read.", innerException)
{
    public string What { get; } = what;
}
