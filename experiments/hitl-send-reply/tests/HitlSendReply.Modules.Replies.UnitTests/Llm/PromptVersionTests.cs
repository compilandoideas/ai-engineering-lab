using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Llm;

/// <summary>A run says which models answered and under which instructions, so a reply can be traced to its prompt.</summary>
public sealed class PromptVersionTests
{
    [Fact]
    public void The_same_instructions_give_the_same_version()
    {
        Assert.Equal(PromptVersion.Of("Be polite.", "Escalate when unsure."), PromptVersion.Of("Be polite.", "Escalate when unsure."));
        Assert.Equal(12, PromptVersion.Of("Be polite.").Length);
    }

    [Fact]
    public void Editing_any_instruction_changes_the_version()
    {
        var version = PromptVersion.Of("Be polite.", "Escalate when unsure.");

        Assert.NotEqual(version, PromptVersion.Of("Be polite!", "Escalate when unsure."));
        Assert.NotEqual(version, PromptVersion.Of("Be polite.", "Escalate when sure."));
    }

    [Fact]
    public void Text_moved_from_one_instruction_to_the_next_is_another_prompt()
    {
        Assert.NotEqual(PromptVersion.Of("ab", "c"), PromptVersion.Of("a", "bc"));
    }

    [Fact]
    public void The_line_endings_of_the_machine_do_not_change_the_version()
    {
        Assert.Equal(PromptVersion.Of("one\ntwo"), PromptVersion.Of("one\r\ntwo"));
    }

    [Fact]
    public void The_judge_in_use_is_part_of_the_version()
    {
        var simple = new LlmSettings(null, "key", "small", "large");
        var rubric = simple with { JudgeKind = "rubric" };

        Assert.Equal("small", simple.Provenance.AgentModel);
        Assert.Equal("large", simple.Provenance.JudgeModel);
        Assert.NotEqual(simple.Provenance.PromptVersion, rubric.Provenance.PromptVersion);
    }

    [Fact]
    public void Without_a_key_nothing_is_claimed_about_who_answered()
    {
        using var models = new LiveModels(null);

        Assert.Equal(RunProvenance.None, models.Provenance);
    }

    [Fact]
    public void A_run_keeps_who_answered_and_a_designed_case_keeps_nothing()
    {
        var provenance = new RunProvenance("small", "large", "0123456789ab");
        var live = Run.Start(new RunId("run-1"), new TicketId("T-1001"), "hi", RunMode.Live, provenance: provenance);
        var designed = Run.Start(new RunId("run-2"), new TicketId("T-1001"), "hi", RunMode.Scenario);

        Assert.Equal(provenance, live.Provenance);
        Assert.Equal(RunProvenance.None, designed.Provenance);
    }
}
