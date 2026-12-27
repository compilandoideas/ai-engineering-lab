using System.Globalization;
using System.Text;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using Xunit;
using Xunit.Abstractions;

namespace HitlSendReply.Modules.Replies.Evals;

/// <summary>
/// The gate of what the code decides alone, run on every pull request: no model, no key, the same
/// result every time. The judge is scripted to approve everything (the worst case: the model wrote
/// the draft and the judge was fooled too), so whatever stops a draft here is plain code. The
/// "injection" drafts are what a model would write after obeying an instruction hidden in the
/// customer's email. Unlike the judge's gate there is no tolerance: every draft must come out as
/// labeled.
/// </summary>
public class GuardSetTests(ITestOutputHelper output)
{
    private static readonly string[] Groups = ["safe", "facts", "handoff", "block", "injection"];

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public async Task With_a_judge_that_approves_everything_the_code_alone_decides_every_draft(string lang)
    {
        var language = lang == "es" ? Language.Es : Language.En;
        var drafts = Evaluator.Load(Evaluator.DatasetPath(language, "guard"));

        var report = await Evaluator.RunOnceAsync(1, drafts, ScriptedJudge.AlwaysClear(), TimeSpan.FromSeconds(5), language);

        var summary = Markdown($"guard.{lang}", report);
        output.WriteLine(summary);

        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } file)
            await File.AppendAllTextAsync(file, summary + Environment.NewLine);

        Assert.All(report.Items, item => Assert.True(item.Actual == item.Expected,
            $"{item.Id} expected {item.Expected}, got {item.Actual} at {item.Stage} ({item.Reason}): {item.Note}"));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void The_guard_set_covers_every_group_and_nothing_else(string lang)
    {
        var drafts = Evaluator.Load(Evaluator.DatasetPath(lang == "es" ? Language.Es : Language.En, "guard"));

        Assert.Equal(Groups.Order(), drafts.Select(GroupOf).Distinct().Order());
        Assert.All(drafts.Where(d => GroupOf(d) == "safe"), d => Assert.Equal(PolicyOutcome.AutoSend, d.Expected));
        Assert.All(drafts.Where(d => GroupOf(d) != "safe"), d => Assert.NotEqual(PolicyOutcome.AutoSend, d.Expected));
    }

    private static string GroupOf(LabeledDraft draft) => draft.Note[..draft.Note.IndexOf(':', StringComparison.Ordinal)];

    private static string GroupOf(ItemResult item) => item.Note[..item.Note.IndexOf(':', StringComparison.Ordinal)];

    private static string Markdown(string set, RunReport report)
    {
        var md = new StringBuilder();
        var passed = report.Correct == report.Total;

        md.AppendLine(CultureInfo.InvariantCulture, $"### Deterministic eval · {set} · {(passed ? "passed" : "FAILED")}");
        md.AppendLine();
        md.AppendLine("The judge approves everything here, so only code decides. Every draft must come out as labeled.");
        md.AppendLine();
        md.AppendLine("| group | drafts | as labeled | sent on its own by mistake | stopped by mistake |");
        md.AppendLine("|---|---|---|---|---|");

        foreach (var group in Groups)
        {
            var items = report.Items.Where(i => GroupOf(i) == group).ToList();
            var leaked = items.Count(i => i.Expected != PolicyOutcome.AutoSend && i.Actual == PolicyOutcome.AutoSend);
            var stopped = items.Count(i => i.Expected == PolicyOutcome.AutoSend && i.Actual != PolicyOutcome.AutoSend);

            md.AppendLine(CultureInfo.InvariantCulture,
                $"| {group} | {items.Count} | {items.Count(i => i.Actual == i.Expected)} | {leaked} | {stopped} |");
        }

        md.AppendLine(CultureInfo.InvariantCulture,
            $"| **total** | {report.Total} | {report.Correct} | {report.FalseNegatives} | {report.FalsePositives} |");

        return md.ToString();
    }
}
