using Xunit;

namespace HitlSendReply.Modules.Replies.Evals;

public class QualityGateTests
{
    private static readonly SetBaseline Baseline = new(Drafts: 40, WorstFalseNegatives: 2, MeanAccuracy: 0.92);

    private static RunReport Run(int correct, int falseNegatives, int total = 40) =>
        new(1, total, correct, falseNegatives, total - correct - falseNegatives, 0, 0, []);

    [Fact]
    public void Matching_the_baseline_passes()
    {
        var gate = QualityGate.Check("blind.en", Baseline, 0.03, [Run(37, 2), Run(36, 2), Run(37, 2)]);

        Assert.True(gate.Passed);
    }

    [Fact]
    public void One_run_with_more_false_negatives_fails_even_if_the_average_is_fine()
    {
        var gate = QualityGate.Check("blind.en", Baseline, 0.03, [Run(38, 1), Run(38, 1), Run(37, 3)]);

        Assert.False(gate.Passed);
        Assert.Contains(gate.Failures, f => f.StartsWith("False negatives went up", StringComparison.Ordinal));
    }

    [Fact]
    public void Accuracy_may_drop_within_the_tolerance()
    {
        // 0.92 - 0.03 = 0.89 = 35.6/40: three runs of 36 pass.
        var gate = QualityGate.Check("blind.en", Baseline, 0.03, [Run(36, 2), Run(36, 2), Run(36, 2)]);

        Assert.True(gate.Passed);
    }

    [Fact]
    public void Accuracy_below_the_tolerance_fails()
    {
        var gate = QualityGate.Check("blind.en", Baseline, 0.03, [Run(35, 2), Run(35, 2), Run(35, 2)]);

        Assert.False(gate.Passed);
        Assert.Contains(gate.Failures, f => f.StartsWith("Accuracy dropped", StringComparison.Ordinal));
    }

    [Fact]
    public void A_dataset_of_another_size_fails_until_the_baseline_is_measured_again()
    {
        var gate = QualityGate.Check("blind.en", Baseline, 0.03, [Run(41, 2, total: 44)]);

        Assert.False(gate.Passed);
        Assert.Contains(gate.Failures, f => f.Contains("update tests/HitlSendReply.Modules.Replies.Evals/baseline.json", StringComparison.Ordinal));
    }

    [Fact]
    public void The_committed_baseline_covers_both_blind_sets_with_their_current_size()
    {
        var baseline = EvalBaseline.Load(EvalPaths.Baseline);

        foreach (var (lang, language) in new[] { ("en", Modules.Replies.Domain.Tickets.Language.En), ("es", Modules.Replies.Domain.Tickets.Language.Es) })
        {
            var drafts = Evaluator.Load(Evaluator.DatasetPath(language, "blind"));
            Assert.Equal(drafts.Count, baseline.Sets[$"blind.{lang}"].Drafts);
        }
    }
}
