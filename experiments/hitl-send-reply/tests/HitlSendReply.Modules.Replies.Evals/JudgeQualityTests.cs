using Microsoft.Extensions.Configuration;
using System.Globalization;
using System.Text.Json;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using Xunit;
using Xunit.Abstractions;

namespace HitlSendReply.Modules.Replies.Evals;

/// <summary>
/// The quality gate: the real judge on the blind set, compared with tests/HitlSendReply.Modules.Replies.Evals/baseline.json.
/// Run it with <c>LAB_EVAL=1 dotnet test tests/HitlSendReply.Modules.Replies.Evals --filter Category=Eval</c>.
/// LAB_EVAL_RUNS sets the runs per language (default 3).
/// </summary>
public class JudgeQualityTests(ITestOutputHelper output)
{
    [LiveEvalTheory]
    [Trait("Category", "Eval")]
    [InlineData("en")]
    [InlineData("es")]
    public async Task The_judge_does_not_regress_on_the_blind_set(string lang)
    {
        var settings = Settings();
        var baseline = EvalBaseline.Load(EvalPaths.Baseline);
        Assert.True(settings.JudgeModel == baseline.JudgeModel && settings.JudgeKind == baseline.Judge,
            $"The baseline was measured with {baseline.JudgeModel} ({baseline.Judge}), this run uses " +
            $"{settings.JudgeModel} ({settings.JudgeKind}). Measure the new model and update tests/HitlSendReply.Modules.Replies.Evals/baseline.json.");

        var set = $"blind.{lang}";
        var reports = await MeasureAsync(settings, lang, "blind");
        var gate = QualityGate.Check(set, baseline.Sets[set], baseline.AccuracyTolerance, reports);
        await WriteAsync(new EvaluationReport(settings.JudgeModel, lang, DateTimeOffset.UtcNow, reports), set, gate);
        output.WriteLine(gate.ToMarkdown());

        Assert.True(gate.Passed, string.Join(Environment.NewLine, gate.Failures));
    }

    /// <summary>
    /// The development set, to iterate on the prompt: measures and writes the report, never gates (the judge was tuned
    /// on these drafts, so passing them proves little). <c>--filter Category=EvalDev</c>.
    /// </summary>
    [LiveEvalTheory]
    [Trait("Category", "EvalDev")]
    [InlineData("en")]
    [InlineData("es")]
    public async Task Measure_the_development_set(string lang)
    {
        var settings = Settings();
        var reports = await MeasureAsync(settings, lang, "dev");
        await WriteAsync(new EvaluationReport(settings.JudgeModel, lang, DateTimeOffset.UtcNow, reports), $"dev.{lang}", gate: null);
    }

    /// <summary>
    /// The same settings the app uses: the key stored once in the AppHost's user secrets
    /// (Parameters:openai-api-key), then the "Llm" section and OPENAI_API_KEY from the environment (CI).
    /// </summary>
    private static LlmSettings Settings()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(AppHostUserSecretsId)
            .AddEnvironmentVariables()
            .Build();
        var options = configuration.GetSection(LlmOptions.SectionName).Get<LlmOptions>() ?? new LlmOptions();
        options.ApiKey ??= configuration["Parameters:openai-api-key"];
        return LlmSettings.From(options, configuration["OPENAI_API_KEY"])
            ?? throw new InvalidOperationException(LlmSettings.MissingMessage);
    }

    private const string AppHostUserSecretsId = "hitl-send-reply-apphost";

    private async Task<IReadOnlyList<RunReport>> MeasureAsync(LlmSettings settings, string lang, string set)
    {
        var language = lang == "es" ? Language.Es : Language.En;
        var drafts = Evaluator.Load(Evaluator.DatasetPath(language, set));
        var runs = int.TryParse(Environment.GetEnvironmentVariable("LAB_EVAL_RUNS"), out var n) && n > 0 ? n : 3;

        using var judgeModel = settings.CreateChatClient(settings.JudgeModel);
        var judge = settings.CreateJudge(judgeModel);
        var reports = new List<RunReport>();
        for (var run = 1; run <= runs; run++)
        {
            var report = await Evaluator.RunOnceAsync(run, drafts, judge, TimeSpan.FromSeconds(60), language);
            reports.Add(report);
            output.WriteLine($"Run {run}: correct {report.Correct}/{report.Total} · false negatives {report.FalseNegatives} · " +
                             $"false positives {report.FalsePositives}");
            foreach (var miss in report.Items.Where(i => i.Actual != i.Expected))
            {
                output.WriteLine($"   {miss.Id} expected {miss.Expected}, got {miss.Actual} at {miss.Stage}: {miss.Note}");
            }
        }

        return reports;
    }

    /// <summary>The full report goes to tests/HitlSendReply.Modules.Replies.Evals/results/ (a CI artifact) and the table to the GitHub job summary.</summary>
    private static async Task WriteAsync(EvaluationReport evaluation, string set, GateResult? gate)
    {
        Directory.CreateDirectory(EvalPaths.Results);
        var model = string.Join("_", evaluation.Model.Split(Path.GetInvalidFileNameChars()));
        var file = Path.Combine(EvalPaths.Results,
            string.Create(CultureInfo.InvariantCulture, $"{evaluation.At:yyyyMMdd-HHmmss}-{set}-{model}.json"));
        await File.WriteAllTextAsync(file, JsonSerializer.Serialize(new { evaluation, gate }, Evaluator.Json));

        if (gate is not null && Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
        {
            await File.AppendAllTextAsync(summary, gate.ToMarkdown() + Environment.NewLine);
        }
    }
}
