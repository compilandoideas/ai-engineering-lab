using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using HitlSendReply.Common.Presentation.Endpoints;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.Modules.Replies.ArchitectureTests.Layers;

/// <summary>
/// One endpoint class per aggregate (RunsEndpoints, TicketsEndpoints): internal and sealed, in the
/// folder the aggregate has in Application (Presentation/Runs for Application/Runs), with one route
/// per use case. What the module answers to (other modules' integration events) follows the same
/// rules, in the folder of the aggregate it acts on.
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
    public void Each_integration_event_handler_sits_in_an_aggregate_folder_Application_has()
    {
        var handlers = Presentation.GetTypes()
            .Where(type => typeof(IIntegrationEventHandler).IsAssignableFrom(type) && type is { IsClass: true, IsAbstract: false })
            .ToList();

        Assert.NotEmpty(handlers);
        Assert.All(handlers, handler =>
        {
            var aggregate = handler.Namespace!.Replace(PresentationRoot, "", StringComparison.Ordinal);
            Assert.Contains(Application.GetTypes(), type => type.Namespace?.StartsWith($"{ApplicationRoot}{aggregate}.", StringComparison.Ordinal) == true);
        });
    }
}
