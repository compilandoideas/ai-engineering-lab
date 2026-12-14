using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.IntegrationEvents;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.Modules.Replies.ArchitectureTests.Layers;

/// <summary>
/// The dependency rule inside the Replies module, checked on the compiled assemblies. Domain knows
/// only the common domain. Application knows Domain, its integration events and the HTTP contract,
/// never an adapter, the web or a model framework. Presentation (minimal API endpoints) knows
/// Application, never an adapter. Infrastructure holds Microsoft Agent Framework and the model
/// clients. IntegrationEvents is plain data that other modules may reference.
/// </summary>
public class LayerTests
{
    private static readonly Assembly Domain = typeof(Ticket).Assembly;
    private static readonly Assembly Application = Replies.Application.AssemblyReference.Assembly;
    private static readonly Assembly Infrastructure = typeof(SupportRunner).Assembly;
    private static readonly Assembly Presentation = Replies.Presentation.AssemblyReference.Assembly;
    private static readonly Assembly IntegrationEvents = typeof(ReplySentIntegrationEvent).Assembly;
    private static readonly Assembly CommonDomain = typeof(Result).Assembly;
    private static readonly Assembly CommonApplication = typeof(IEventBus).Assembly;

    private const string Api = "HitlSendReply.Api";

    private static readonly string[] ModelFrameworks = ["Microsoft.Agents.AI", "Microsoft.Extensions.AI", "OpenAI"];

    private static List<string> References(Assembly assembly) => assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

    private static string Name(Assembly assembly) => assembly.GetName().Name!;

    [Fact]
    public void Domain_references_only_the_common_domain_and_no_framework()
    {
        var references = References(Domain);

        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply", StringComparison.Ordinal) && r != Name(CommonDomain));
        Assert.DoesNotContain(references, r => ModelFrameworks.Any(f => r.StartsWith(f, StringComparison.Ordinal))
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) || r.StartsWith("Microsoft.Extensions", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_knows_no_adapter_no_web_and_no_model_framework()
    {
        var references = References(Application);

        Assert.DoesNotContain(Name(Infrastructure), references);
        Assert.DoesNotContain(Name(Presentation), references);
        Assert.DoesNotContain(Api, references);
        Assert.DoesNotContain(references, r => ModelFrameworks.Any(f => r.StartsWith(f, StringComparison.Ordinal))
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Presentation_sends_commands_and_knows_no_adapter()
    {
        var references = References(Presentation);

        Assert.Contains(Name(Application), references);
        Assert.DoesNotContain(Name(Infrastructure), references);
        Assert.DoesNotContain(references, r => ModelFrameworks.Any(f => r.StartsWith(f, StringComparison.Ordinal)));
    }

    [Fact]
    public void Infrastructure_knows_no_endpoint_and_no_host()
    {
        var references = References(Infrastructure);

        Assert.DoesNotContain(Name(Presentation), references);
        Assert.DoesNotContain(Api, references);
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Integration_events_are_plain_data_on_the_common_application()
    {
        var references = References(IntegrationEvents);

        Assert.Equal([Name(CommonApplication)], references.Where(r => r.StartsWith("HitlSendReply", StringComparison.Ordinal)));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Domain_events_and_integration_events_do_not_mix()
    {
        // A domain type must not leak to other modules, and a module's domain must not know its public events.
        Assert.DoesNotContain(Name(Domain), References(IntegrationEvents));
        Assert.DoesNotContain(Name(IntegrationEvents), References(Domain));
    }

    [Theory]
    [InlineData("HitlSendReply.Modules.Replies.Domain")]
    [InlineData("HitlSendReply.Modules.Replies.Application")]
    public void The_decision_does_not_depend_on_the_agent_framework_or_the_llm(string @namespace)
    {
        var assembly = @namespace.EndsWith("Domain", StringComparison.Ordinal) ? Domain : Application;
        var result = Types.InAssembly(assembly)
            .That().ResideInNamespace(@namespace)
            .ShouldNot().HaveDependencyOnAny([.. ModelFrameworks, "HitlSendReply.Modules.Replies.Infrastructure"])
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"{@namespace} depends on a framework or an adapter: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Application_holds_ports_and_use_cases_but_no_state()
    {
        // Stores, caches and logs live in Infrastructure behind a port (IActiveRuns, IInboundEmailLog, ...).
        var result = Types.InAssembly(Application)
            .ShouldNot().HaveDependencyOn("System.Collections.Concurrent")
            .GetResult();

        Assert.True(result.IsSuccessful,
            $"Application keeps state: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void The_rule_detects_a_violation()
    {
        // Guard against a rule that passes vacuously: the agent adapter *does* depend on MAF.
        var result = Types.InAssembly(Infrastructure)
            .That().ResideInNamespace("HitlSendReply.Modules.Replies.Infrastructure.Agent")
            .ShouldNot().HaveDependencyOnAny(ModelFrameworks)
            .GetResult();

        Assert.False(result.IsSuccessful);
    }
}
