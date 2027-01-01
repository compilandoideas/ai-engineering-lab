using System.Reflection;
using System.Runtime.CompilerServices;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Notifications.Domain.Deliveries;
using Xunit;

namespace HitlSendReply.Modules.Notifications.ArchitectureTests.Layers;

/// <summary>
/// The aggregate folder (Deliveries) holds only the model: entities, value objects, domain events,
/// enums and error catalogs. The interfaces live in Domain/Abstractions.
/// </summary>
public class DomainModelTests
{
    private static readonly Assembly Domain = typeof(Delivery).Assembly;

    [Fact]
    public void Aggregate_folders_hold_only_the_model()
    {
        var strays = Domain.GetTypes()
            .Where(type => type.Namespace == "HitlSendReply.Modules.Notifications.Domain.Deliveries")
            .Where(type => !type.IsNested && type.GetCustomAttribute<CompilerGeneratedAttribute>() is null && !type.Name.StartsWith('<'))
            .Where(type => !IsModel(type))
            .Select(type => type.Name)
            .ToList();

        Assert.True(strays.Count == 0, $"Not entities, value objects, events, enums or errors: {string.Join(", ", strays)}");
    }

    [Fact]
    public void Interfaces_live_in_abstractions()
    {
        var interfaces = Domain.GetTypes().Where(type => type.IsInterface).ToList();

        Assert.NotEmpty(interfaces);
        Assert.All(interfaces, type => Assert.StartsWith("HitlSendReply.Modules.Notifications.Domain.Abstractions.", type.Namespace));
    }

    private static bool IsModel(Type type) =>
        type.IsEnum
        || typeof(ValueObject).IsAssignableFrom(type)
        || typeof(IEntityId).IsAssignableFrom(type)
        || typeof(DomainEvent).IsAssignableFrom(type)
        || type.BaseType is { IsGenericType: true } baseType && baseType.GetGenericTypeDefinition() == typeof(AggregateRoot<>)
        || (type.IsAbstract && type.IsSealed && type.Name.EndsWith("Errors", StringComparison.Ordinal));
}
