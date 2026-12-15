using Xunit;

namespace HitlSendReply.Modules.Replies.Evals;

/// <summary>
/// A theory that calls the real model. Skipped unless LAB_EVAL=1, so a key in the environment does not turn every
/// local <c>dotnet test</c> into a paid run. With LAB_EVAL=1 and no key the test fails instead of skipping, so the
/// gate cannot pass by measuring nothing.
/// </summary>
public sealed class LiveEvalTheoryAttribute : TheoryAttribute
{
    public LiveEvalTheoryAttribute()
    {
        if (Environment.GetEnvironmentVariable("LAB_EVAL") != "1")
        {
            Skip = "Live eval: set LAB_EVAL=1 and store the key (see the README) to run it.";
        }
    }
}
