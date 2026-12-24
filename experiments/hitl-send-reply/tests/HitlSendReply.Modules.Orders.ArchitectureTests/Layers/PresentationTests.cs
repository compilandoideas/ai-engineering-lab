using System.Reflection;
using HitlSendReply.Common.Presentation.Endpoints;
using Xunit;

namespace HitlSendReply.Modules.Orders.ArchitectureTests.Layers;

/// <summary>What the module serves over HTTP: one internal, sealed IEndpoint per aggregate, in that aggregate's folder.</summary>
public class PresentationTests
{
    private static readonly Assembly Presentation = Orders.Presentation.AssemblyReference.Assembly;

    private const string PresentationRoot = "HitlSendReply.Modules.Orders.Presentation.";

    [Fact]
    public void Endpoints_are_internal_sealed_and_sit_in_their_aggregate_folder()
    {
        var endpoints = Presentation.GetTypes()
            .Where(type => typeof(IEndpoint).IsAssignableFrom(type) && type is { IsClass: true, IsAbstract: false })
            .ToList();

        Assert.Equal(["CustomersEndpoints", "OrdersEndpoints"], endpoints.Select(type => type.Name).Order(StringComparer.Ordinal));
        Assert.All(endpoints, type =>
        {
            Assert.True(type is { IsNotPublic: true, IsSealed: true }, $"{type.Name} is not internal sealed.");
            Assert.Equal($"{PresentationRoot}{type.Name[..^"Endpoints".Length]}", type.Namespace);
        });
    }
}
