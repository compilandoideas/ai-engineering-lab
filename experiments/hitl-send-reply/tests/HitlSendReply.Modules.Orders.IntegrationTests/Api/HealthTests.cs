using System.Net;
using System.Net.Http.Json;
using HitlSendReply.Modules.Orders.IntegrationTests.Support;
using Xunit;

namespace HitlSendReply.Modules.Orders.IntegrationTests.Api;

/// <summary>
/// /health asks every module's database and names the one that fails; /alive only says the process
/// answers. A host of its own: the test stops its database.
/// </summary>
public sealed class HealthTests(OrdersApi api) : IClassFixture<OrdersApi>
{
    private sealed record Check(
        string Name,
        string Status,
        string? Description);

    private sealed record Health(
        string Status,
        List<Check> Checks);

    [DockerFact]
    public async Task Health_names_each_database_and_fails_when_the_database_is_gone_while_alive_still_answers()
    {
        var http = api.CreateClient();

        var up = await http.GetAsync("/health");
        var healthy = (await up.Content.ReadFromJsonAsync<Health>())!;

        Assert.Equal(HttpStatusCode.OK, up.StatusCode);
        Assert.Equal("Healthy", healthy.Status);

        foreach (var database in new[] { "orders-db", "replies-db", "notifications-db" })
            Assert.Equal("Healthy", Assert.Single(healthy.Checks, c => c.Name == database).Status);

        await api.StopDatabaseAsync();

        var down = await http.GetAsync("/health");
        var unhealthy = (await down.Content.ReadFromJsonAsync<Health>())!;
        var alive = await http.GetAsync("/alive");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, down.StatusCode);
        Assert.Equal("Unhealthy", Assert.Single(unhealthy.Checks, c => c.Name == "orders-db").Status);
        Assert.DoesNotContain("Host=", unhealthy.Checks.Select(c => c.Description ?? "").Aggregate("", string.Concat), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
    }
}
