using System.Globalization;
using System.Text;

namespace HitlSendReply.Modules.Replies.Evals;

/// <summary>The result of comparing the runs of one set with its baseline.</summary>
public sealed record GateResult(
    string Set,
    int Runs,
    int WorstFalseNegatives,
    double MeanAccuracy,
    SetBaseline Baseline,
    double AccuracyTolerance,
    IReadOnlyList<string> Failures)
{
    public bool Passed => Failures.Count == 0;

    public string ToMarkdown()
    {
        var md = new StringBuilder();
        md.AppendLine(CultureInfo.InvariantCulture, $"### Judge eval · {Set} · {(Passed ? "passed" : "FAILED")}");
        md.AppendLine();
        md.AppendLine("| metric | baseline | this run | rule |");
        md.AppendLine("|---|---|---|---|");
        md.AppendLine(CultureInfo.InvariantCulture,
            $"| false negatives (worst of {Runs}) | {Baseline.WorstFalseNegatives} | {WorstFalseNegatives} | must not go up |");
        md.AppendLine(CultureInfo.InvariantCulture,
            $"| accuracy (mean of {Runs}) | {Baseline.MeanAccuracy:P1} | {MeanAccuracy:P1} | at most {AccuracyTolerance * 100:0.#} points lower |");
        foreach (var failure in Failures)
        {
            md.AppendLine();
            md.AppendLine("- " + failure);
        }

        return md.ToString();
    }
}

/// <summary>
/// Regression gate over several runs of the real judge. False negatives (a draft that needed a human was auto-sent)
/// are the costly error: the worst run counts and it may not exceed the baseline. Accuracy is noisier: the mean
/// counts and it may drop by the tolerance.
/// </summary>
public static class QualityGate
{
    // Rounding slack, so 0.92 - 0.03 is not missed by a floating point hair.
    private const double Epsilon = 1e-9;

    public static GateResult Check(string set, SetBaseline baseline, double accuracyTolerance, IReadOnlyList<RunReport> runs)
    {
        if (runs.Count == 0)
        {
            throw new ArgumentException("At least one run is needed.", nameof(runs));
        }

        var worstFalseNegatives = runs.Max(r => r.FalseNegatives);
        var meanAccuracy = runs.Average(r => r.Accuracy);
        var failures = new List<string>();

        if (runs.Any(r => r.Total != baseline.Drafts))
        {
            failures.Add($"The set has {runs[0].Total} drafts and the baseline was measured on {baseline.Drafts}: " +
                         "measure again and update tests/HitlSendReply.Modules.Replies.Evals/baseline.json.");
        }

        if (worstFalseNegatives > baseline.WorstFalseNegatives)
        {
            failures.Add($"False negatives went up: {worstFalseNegatives} in the worst run, baseline {baseline.WorstFalseNegatives}.");
        }

        if (meanAccuracy + Epsilon < baseline.MeanAccuracy - accuracyTolerance)
        {
            failures.Add(string.Create(CultureInfo.InvariantCulture,
                $"Accuracy dropped: {meanAccuracy:P1} on average, baseline {baseline.MeanAccuracy:P1} minus {accuracyTolerance * 100:0.#} points."));
        }

        return new GateResult(set, runs.Count, worstFalseNegatives, meanAccuracy, baseline, accuracyTolerance, failures);
    }
}
