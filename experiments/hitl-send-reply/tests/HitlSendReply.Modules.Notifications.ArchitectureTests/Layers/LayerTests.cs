using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using HitlSendReply.Modules.Notifications.Infrastructure.Gateway;
using HitlSendReply.Modules.Notifications.IntegrationEvents;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.Modules.Notifications.ArchitectureTests.Layers;

/// <summary>
/// The dependency rule inside the Notifications module, checked on the compiled assemblies, as in
/// Replies. Domain knows only the common domain. Application knows Domain and its integration events,
/// never an adapter or the web. Presentation knows Application and the Replies events it answers to,
/// never an adapter. Infrastructure holds EF Core and MailKit. IntegrationEvents is plain data.
/// </summary>
public class LayerTests
{
    private static readonly Assembly Domain = typeof(Delivery).Assembly;
    private static readonly Assembly Application = Notifications.Application.AssemblyReference.Assembly;
    private static readonly Assembly Infrastructure = typeof(SmtpOptions).Assembly;
    private static readonly Assembly Presentation = Notifications.Presentation.AssemblyReference.Assembly;
    private static readonly Assembly IntegrationEvents = typeof(EmailDeliveredIntegrationEvent).Assembly;
    private static readonly Assembly CommonDomain = typeof(Result).Assembly;
    private static readonly Assembly CommonApplication = typeof(IEventBus).Assembly;

    private const string Api = "HitlSendReply.Api";

    private static readonly string[] Adapters = ["MailKit", "MimeKit", "Microsoft.EntityFrameworkCore", "Npgsql"];

    private static List<string> References(Assembly assembly) => assembly.GetReferencedAssemblies().Select(a => a.Name!).ToList();

    private static string Name(Assembly assembly) => assembly.GetName().Name!;

    [Fact]
    public void Domain_references_only_the_common_domain_and_no_framework()
    {
        var references = References(Domain);

        Assert.DoesNotContain(references, r => r.StartsWith("HitlSendReply", StringComparison.Ordinal) && r != Name(CommonDomain));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
            || r.StartsWith("Microsoft.Extensions", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_knows_no_adapter_and_no_web()
    {
        var references = References(Application);

        Assert.DoesNotContain(Name(Infrastructure), references);
        Assert.DoesNotContain(Name(Presentation), references);
        Assert.DoesNotContain(Api, references);
        Assert.DoesNotContain(references, r => Adapters.Any(a => r.StartsWith(a, StringComparison.Ordinal))
            || r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Presentation_sends_commands_and_knows_no_adapter()
    {
        var references = References(Presentation);

        Assert.Contains(Name(Application), references);
        Assert.DoesNotContain(Name(Infrastructure), references);
        Assert.DoesNotContain(references, r => Adapters.Any(a => r.StartsWith(a, StringComparison.Ordinal)));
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
        Assert.DoesNotContain(Name(Domain), References(IntegrationEvents));
        Assert.DoesNotContain(Name(IntegrationEvents), References(Domain));
    }

    [Fact]
    public void Only_the_gateway_knows_the_mail_library()
    {
        var result = Types.InAssembly(Infrastructure)
            .That().DoNotResideInNamespace("HitlSendReply.Modules.Notifications.Infrastructure.Gateway")
            .ShouldNot().HaveDependencyOnAny("MailKit", "MimeKit")
            .GetResult();

        Assert.True(result.IsSuccessful, $"MailKit outside Gateway: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
