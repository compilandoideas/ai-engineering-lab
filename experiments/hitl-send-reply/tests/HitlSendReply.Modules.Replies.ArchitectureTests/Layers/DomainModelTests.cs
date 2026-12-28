using System.Reflection;
using HitlSendReply.Common.Domain;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Xunit;

namespace HitlSendReply.Modules.Replies.ArchitectureTests.Layers;

/// <summary>
/// The aggregate folders (Publishing, Runs, Tickets) hold only the model: entities, value objects,
/// domain events, enums and error catalogs. Domain services live in Domain/Services and the
/// interfaces in Domain/Abstractions.
/// </summary>
public class DomainModelTests
{
    private static readonly Assembly Domain = typeof(Ticket).Assembly;

    private static readonly string[] AggregateNamespaces =
    [
        "HitlSendReply.Modules.Replies.Domain.Publishing",
        "HitlSendReply.Modules.Replies.Domain.Runs",
        "HitlSendReply.Modules.Replies.Domain.Tickets",
    ];

    [Fact]
    public void Aggregate_folders_hold_only_the_model()
    {
        var strays = Domain.GetTypes()
            .Where(type => AggregateNamespaces.Contains(type.Namespace))
            .Where(type => !type.IsNested && !IsCompilerGenerated(type))
            .Where(type => !IsModel(type))
            .Select(type => type.Name)
            .ToList();

        Assert.True(strays.Count == 0, $"Not entities, value objects, events, enums or errors: {string.Join(", ", strays)}");
    }

    [Fact]
    public void Domain_services_and_interfaces_have_their_own_folders()
    {
        var services = Domain.GetTypes().Where(type => type.Namespace == "HitlSendReply.Modules.Replies.Domain.Services");
        var interfaces = Domain.GetTypes().Where(type => type.IsInterface);

        Assert.Contains(services, type => type.Name == "PublishPolicy");
        Assert.All(interfaces, type => Assert.StartsWith("HitlSendReply.Modules.Replies.Domain.Abstractions.", type.Namespace));
    }

    private static bool IsModel(Type type) =>
        type.IsEnum
        || typeof(ValueObject).IsAssignableFrom(type)
        || typeof(IEntityId).IsAssignableFrom(type)
        || typeof(DomainEvent).IsAssignableFrom(type)
        || InheritsGeneric(type, typeof(Entity<>))
        || (type.IsAbstract && type.IsSealed && type.Name.EndsWith("Errors", StringComparison.Ordinal));

    private static bool InheritsGeneric(Type type, Type generic)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == generic)
                return true;
        }

        return false;
    }

    private static bool IsCompilerGenerated(Type type) =>
        type.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is not null
        || type.Name.StartsWith('<');
}
