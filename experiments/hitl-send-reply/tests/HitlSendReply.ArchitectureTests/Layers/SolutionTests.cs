using System.Reflection;
using HitlSendReply.Api;
using HitlSendReply.Common.Application;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Infrastructure;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Contracts.Replies.Runs;
using HitlSendReply.Web.Client.Api;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.ArchitectureTests.Layers;

/// <summary>
/// The rules between projects: modules talk to each other only through integration events, common
/// never knows a module, the host only composes, the UI reaches the agent only through the HTTP
/// contract, the Inbox service (the email provider, outside the product) shares nothing with the
/// product but that contract, and the customer's mail knows only the mail server. One module per row of <see cref="Modules"/>: add the next one there.
/// </summary>
public class SolutionTests
{
    private static readonly Assembly Api = typeof(ApiMarker).Assembly;
    private static readonly Assembly Contract = typeof(RunDto).Assembly;
    private static readonly Assembly CommonDomain = typeof(Result).Assembly;
    private static readonly Assembly CommonApplication = typeof(ApplicationConfiguration).Assembly;
    private static readonly Assembly CommonInfrastructure = typeof(InfrastructureConfiguration).Assembly;
    private static readonly Assembly CommonPresentation = typeof(IEndpoint).Assembly;
    private static readonly Assembly Web = typeof(HitlSendReply.Web.Components.App).Assembly;
    private static readonly Assembly WebClient = typeof(AgentApiClient).Assembly;
    private static readonly Assembly Inbox = typeof(HitlSendReply.Inbox.Mailbox.MailboxService).Assembly;
    private static readonly Assembly Customer = typeof(HitlSendReply.Customer.Mail.MailpitClient).Assembly;

    /// <summary>Every module's layers, as the host loads them.</summary>
    private static readonly string[] Modules = ["Replies", "Notifications", "Orders"];

    private static readonly string[] Layers = ["Domain", "Application", "Infrastructure", "Presentation", "IntegrationEvents"];

    private static readonly string[] ModelFrameworks = ["Microsoft.Agents.AI", "Microsoft.Extensions.AI", "OpenAI"];

    private static List<string> References(Assembly assembly) => assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

    private static string Name(Assembly assembly) => assembly.GetName().Name!;

    private static Assembly ModuleLayer(string module, string layer) => Assembly.Load($"HitlSendReply.Modules.{module}.{layer}");

    [Fact]
    public void A_module_reaches_another_module_only_through_its_public_api_and_its_integration_events()
    {
        // What a module tells (IntegrationEvents) and what it can be asked (PublicApi): nothing else
        // of it is another module's business, not its domain, its handlers or its tables.
        foreach (var module in Modules)
        {
            foreach (var layer in Layers)
            {
                var others = References(ModuleLayer(module, layer))
                    .Where(r => r.StartsWith("HitlSendReply.Modules.", StringComparison.Ordinal)
                        && !r.StartsWith($"HitlSendReply.Modules.{module}.", StringComparison.Ordinal));

                Assert.All(others, r => Assert.True(
                    r.EndsWith(".IntegrationEvents", StringComparison.Ordinal) || r.EndsWith(".PublicApi", StringComparison.Ordinal),
                    $"{module}.{layer} references {r}"));
            }
        }
    }

    [Fact]
    public void What_a_module_can_be_asked_is_plain_data_that_references_nothing_in_the_solution()
    {
        // The order catalog and its facts: no domain type of Orders, no common layer, no framework.
        var references = References(typeof(HitlSendReply.Modules.Orders.PublicApi.IOrderCatalog).Assembly);

        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void The_contract_references_nothing_in_the_solution_nor_a_framework()
    {
        var references = References(Contract);

        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => ModelFrameworks.Any(f => r.StartsWith(f, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(typeof(AgentApiClient))]
    [InlineData(typeof(HitlSendReply.Web.Components.App))]
    public void The_ui_reaches_the_agent_only_through_the_contract(Type uiType)
    {
        var references = References(uiType.Assembly);

        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply", StringComparison.Ordinal)
            && !r.StartsWith("HitlSendReply.Web", StringComparison.Ordinal) && r != Name(Contract) && r != "HitlSendReply.ServiceDefaults");
        Assert.DoesNotContain(references, r => ModelFrameworks.Any(f => r.StartsWith(f, StringComparison.Ordinal)));
    }

    [Fact]
    public void The_agent_api_knows_nothing_about_the_mailbox_or_the_ui()
    {
        var assemblies = Modules.SelectMany(m => Layers.Select(l => ModuleLayer(m, l))).Append(Api);

        foreach (var assembly in assemblies)
        {
            Assert.DoesNotContain(References(assembly), r => r.StartsWith("HitlSendReply.Web", StringComparison.Ordinal)
                || r.StartsWith("HitlSendReply.Inbox", StringComparison.Ordinal) || r == "MudBlazor");
        }
    }

    [Fact]
    public void The_inbox_service_shares_only_the_http_contract_with_the_product()
    {
        // It stands for an email provider: it calls the agent's webhook and reads its runs over HTTP,
        // and no module, common project or screen is part of it.
        var references = References(Inbox).Where(r => r.StartsWith("HitlSendReply", StringComparison.Ordinal));

        Assert.All(references, r => Assert.Contains(r, new[] { Name(Contract), "HitlSendReply.ServiceDefaults" }));
    }

    [Fact]
    public void The_customer_mail_knows_only_the_mail_server()
    {
        // The customer writes to support as anyone would: by email. No contract, no screen, no module.
        Assert.DoesNotContain(References(Customer), r => r.StartsWith("HitlSendReply", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Web")]
    [InlineData("WebClient")]
    public void The_web_holds_no_database(string project)
    {
        // The Web serves the screens and forwards /api and /mailbox: the data belongs to the API and the Inbox service.
        var references = References(project == "Web" ? Web : WebClient);

        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || r.StartsWith("Npgsql", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply.Inbox", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_a_module_infrastructure_knows_the_database()
    {
        var assemblies = Modules.SelectMany(m => Layers.Where(l => l != "Infrastructure").Select(l => ModuleLayer(m, l))).Append(Api);

        foreach (var assembly in assemblies)
        {
            Assert.DoesNotContain(References(assembly), r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                || r.StartsWith("Npgsql", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Only_infrastructure_knows_the_message_bus()
    {
        // Wolverine sits behind IEventBus and IIntegrationEventHandler: Common.Infrastructure, a module's
        // Infrastructure and the host may know it; nothing a module's business is written in does.
        var assemblies = Modules.SelectMany(m => Layers.Where(l => l != "Infrastructure").Select(l => ModuleLayer(m, l)))
            .Concat([CommonDomain, CommonApplication, CommonPresentation, Contract]);

        foreach (var assembly in assemblies)
        {
            Assert.DoesNotContain(References(assembly), r => r.StartsWith("Wolverine", StringComparison.Ordinal)
                || r.StartsWith("JasperFx", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void The_common_domain_references_nothing_in_the_solution_nor_a_framework()
    {
        var references = References(CommonDomain);

        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
            || r.StartsWith("Microsoft.Extensions", StringComparison.Ordinal));
    }

    [Fact]
    public void Common_never_knows_a_module()
    {
        foreach (var assembly in new[] { CommonDomain, CommonApplication, CommonInfrastructure, CommonPresentation })
        {
            Assert.DoesNotContain(References(assembly), r => r.StartsWith("HitlSendReply.Modules", StringComparison.Ordinal));

            var result = Types.InAssembly(assembly)
                .ShouldNot().HaveDependencyOn("HitlSendReply.Modules")
                .GetResult();
            Assert.True(result.IsSuccessful,
                $"{Name(assembly)} depends on a module: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }
    }

    [Fact]
    public void The_common_application_knows_no_web_and_no_model_framework()
    {
        var references = References(CommonApplication);

        Assert.DoesNotContain(references, r => ModelFrameworks.Any(f => r.StartsWith(f, StringComparison.Ordinal))
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void The_common_infrastructure_knows_only_the_common_application()
    {
        var references = References(CommonInfrastructure).Where(r => r.StartsWith("HitlSendReply", StringComparison.Ordinal));

        Assert.Equal([Name(CommonApplication)], references);
    }

    [Fact]
    public void The_client_is_built_on_the_contract() =>
        Assert.Contains(Name(Contract), References(typeof(AgentApiClient).Assembly));
}
