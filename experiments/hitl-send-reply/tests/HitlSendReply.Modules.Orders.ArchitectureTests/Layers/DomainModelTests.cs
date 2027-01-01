using System.Reflection;
using System.Runtime.CompilerServices;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Orders.Domain.Orders;
using Xunit;

namespace HitlSendReply.Modules.Orders.ArchitectureTests.Layers;

/// <summary>
/// The aggregate folders (Customers, Orders) hold only the model: entities, their ids, value objects,
/// domain events, enums and error catalogs. The interfaces live in Domain/Abstractions.
/// </summary>
public class DomainModelTests
{
    private static readonly Assembly Domain = typeof(Order).Assembly;

    private static readonly string[] AggregateFolders =
    [
        "HitlSendReply.Modules.Orders.Domain.Customers",
        "HitlSendReply.Modules.Orders.Domain.Orders",
    ];

    [Fact]
    public void Aggregate_folders_hold_only_the_model()
    {
        var strays = Domain.GetTypes()
            .Where(type => AggregateFolders.Contains(type.Namespace))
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
        Assert.All(interfaces, type => Assert.StartsWith("HitlSendReply.Modules.Orders.Domain.Abstractions.", type.Namespace));
    }

    private static bool IsModel(Type type) =>
        type.IsEnum
        || typeof(ValueObject).IsAssignableFrom(type)
        || typeof(IEntityId).IsAssignableFrom(type)
        || typeof(DomainEvent).IsAssignableFrom(type)
        || IsEntity(type)
        || (type.IsAbstract && type.IsSealed && type.Name.EndsWith("Errors", StringComparison.Ordinal));

    private static bool IsEntity(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Entity<>))
                return true;
        }

        return false;
    }
}
