using System.Text.Json;

namespace HitlSendReply.Modules.Replies.Evals;

/// <summary>The accepted numbers of one set, e.g. <c>blind.es</c>.</summary>
public sealed record SetBaseline(
    int Drafts,
    int WorstFalseNegatives,
    double MeanAccuracy);

/// <summary>
/// <c>tests/HitlSendReply.Modules.Replies.Evals/baseline.json</c>: what the judge scored when its numbers were last accepted. The gate fails on a
/// regression from it, not on a fixed target. Whoever improves the judge updates it in the same pull request.
/// </summary>
public sealed record EvalBaseline(
    string JudgeModel,
    string Judge,
    string MeasuredAt,
    string Source,
    double AccuracyTolerance,
    IReadOnlyDictionary<string, SetBaseline> Sets)
{
    public static EvalBaseline Load(string path) =>
        JsonSerializer.Deserialize<EvalBaseline>(File.ReadAllText(path), Evaluator.Json)
        ?? throw new InvalidDataException($"{path} is empty.");
}

/// <summary>Paths under the experiment root, found from the test output folder.</summary>
public static class EvalPaths
{
    public static string Root { get; } = FindRoot();

    public static string Baseline => Path.Combine(Root, "tests", "HitlSendReply.Modules.Replies.Evals", "baseline.json");

    public static string Results => Path.Combine(Root, "tests", "HitlSendReply.Modules.Replies.Evals", "results");

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HitlSendReply.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("HitlSendReply.slnx not found above " + AppContext.BaseDirectory);
    }
}
