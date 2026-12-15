using System.Reflection;
using HitlSendReply.Common.Application.EventBus;
using NetArchTest.Rules;
using Xunit;

namespace HitlSendReply.Modules.Notifications.ArchitectureTests.Layers;

/// <summary>
/// What the module takes from the queue (other modules' integration events) is internal and sealed,
/// in Presentation/Consumers, and nothing else sits in that folder.
/// </summary>
public class PresentationTests
{
    private static readonly Assembly Presentation = Notifications.Presentation.AssemblyReference.Assembly;

    private const string PresentationRoot = "HitlSendReply.Modules.Notifications.Presentation.";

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
