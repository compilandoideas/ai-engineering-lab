using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Presentation.Endpoints;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.Modules.Replies.ArchitectureTests.Layers;

/// <summary>
/// One endpoint class per aggregate (RunsEndpoints, TicketsEndpoints): internal and sealed, in the
/// folder the aggregate has in Application (Presentation/Runs for Application/Runs), with one route
/// per use case. What the module takes from the queue (other modules' integration events) sits apart,
/// in Presentation/Consumers: internal and sealed too, and nothing else in that folder.
/// </summary>
public class PresentationTests
{
    private static readonly Assembly Presentation = Replies.Presentation.AssemblyReference.Assembly;
    private static readonly Assembly Application = Replies.Application.AssemblyReference.Assembly;

    private const string PresentationRoot = "HitlSendReply.Modules.Replies.Presentation.";
    private const string ApplicationRoot = "HitlSendReply.Modules.Replies.Application.";

    [Fact]
    public void Endpoints_are_internal_and_sealed()
    {
        var result = Types.InAssembly(Presentation)
            .That().ImplementInterface(typeof(IEndpoint))
            .Should().NotBePublic().And().BeSealed()
            .GetResult();

        Assert.True(result.IsSuccessful, $"Not internal sealed: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Each_aggregate_has_one_endpoint_class_in_its_folder()
    {
        var endpoints = Presentation.GetTypes()
            .Where(type => typeof(IEndpoint).IsAssignableFrom(type) && type.IsClass)
            .ToList();

        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
        {
            var aggregate = endpoint.Namespace!.Replace(PresentationRoot, "", StringComparison.Ordinal);
            Assert.Equal($"{aggregate}Endpoints", endpoint.Name);
            Assert.Contains(Application.GetTypes(), type => type.Namespace?.StartsWith($"{ApplicationRoot}{aggregate}.", StringComparison.Ordinal) == true);
        });
        Assert.Equal(endpoints.Count, endpoints.Select(endpoint => endpoint.Namespace).Distinct().Count());
    }

    [Fact]
    public void Integration_event_handlers_are_internal_and_sealed()
    {
        var result = Types.InAssembly(Presentation)
            .That().ImplementInterface(typeof(IIntegrationEventHandler))
            .Should().NotBePublic().And().BeSealed()
            .GetResult();

        Assert.True(result.IsSuccessful, $"Not internal sealed: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }

    [Fact]
    public void Integration_event_handlers_sit_in_Consumers_and_only_they_do()
    {
        // Consumers/ is what the module takes from the queue; the aggregate folders are what it serves over HTTP.
        var handlers = Presentation.GetTypes()
            .Where(type => typeof(IIntegrationEventHandler).IsAssignableFrom(type) && type is { IsClass: true, IsAbstract: false })
            .ToList();
        var inConsumers = Presentation.GetTypes()
            .Where(type => type.Namespace == $"{PresentationRoot}Consumers" && !type.IsNested && type.Name.IndexOf('<') < 0)
            .ToList();

        Assert.NotEmpty(handlers);
        Assert.All(handlers, handler => Assert.Equal($"{PresentationRoot}Consumers", handler.Namespace));
        Assert.All(inConsumers, type => Assert.True(typeof(IIntegrationEventHandler).IsAssignableFrom(type),
            $"{type.Name} is in Presentation/Consumers but does not handle an integration event."));
    }
}
