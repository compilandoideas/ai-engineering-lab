using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.Modules.Notifications.ArchitectureTests.Layers;

/// <summary>
/// What the module answers to (other modules' integration events) is internal and sealed, in the
/// folder of the aggregate it acts on, the one Application has (Presentation/Deliveries for Application/Deliveries).
/// </summary>
public class PresentationTests
{
    private static readonly Assembly Presentation = Notifications.Presentation.AssemblyReference.Assembly;
    private static readonly Assembly Application = Notifications.Application.AssemblyReference.Assembly;

    private const string PresentationRoot = "HitlSendReply.Modules.Notifications.Presentation.";
    private const string ApplicationRoot = "HitlSendReply.Modules.Notifications.Application.";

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
    public void Each_handler_sits_in_an_aggregate_folder_Application_has()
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
