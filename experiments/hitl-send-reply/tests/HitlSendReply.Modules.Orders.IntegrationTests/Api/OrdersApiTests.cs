using System.Net;
using System.Net.Http.Json;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HitlSendReply.Modules.Orders.IntegrationTests.Api;

/// <summary>Customers and orders over HTTP, stored in Postgres.</summary>
public sealed class OrdersApiTests(OrdersApi api) : IClassFixture<OrdersApi>
{
    private static readonly CreateOrderLineRequest[] TwoLines = [new("Mechanical keyboard", 1, 80.00m), new("Keycap set", 2, 12.50m)];

    private HttpClient Http => api.CreateClient();

    private async Task<CustomerDto> NewCustomerAsync(string language = "en")
    {
        var response = await Http.PostAsJsonAsync("/api/customers",
            new CreateCustomerRequest("Camila Reyes", $"camila.{Guid.NewGuid():n}@example.com", language));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerDto>())!;
    }

    private static CreateOrderRequest Order(Guid customerId, string? number = null, params CreateOrderLineRequest[] lines) =>
        new(customerId, number, "Shipped", new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 9), lines);

    [DockerFact]
    public async Task The_database_starts_with_the_sample_customers_and_orders()
    {
        var customers = await Http.GetFromJsonAsync<List<CustomerDto>>("/api/customers");
        var ana = Assert.Single(customers!, c => c.Address == "ana.perez@example.com");
        var orders = await Http.GetFromJsonAsync<List<OrderDto>>($"/api/customers/{ana.Id}/orders");

        var order = Assert.Single(orders!);
        Assert.Equal(("A-1042", "Shipped", 129.90m), (order.Number, order.Status, order.Total));
        Assert.Equal(["Wireless headphones", "Spare ear cushions"], order.Lines.Select(l => l.Name));

        await using var db = await api.Contexts.CreateDbContextAsync();
        Assert.True(await db.Customers.CountAsync() >= 9);
    }

    [DockerFact]
    public async Task An_order_is_created_with_its_products_and_read_back()
    {
        var customer = await NewCustomerAsync("es");

        var response = await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, lines: TwoLines));
        var created = (await response.Content.ReadFromJsonAsync<OrderDto>())!;
        var read = await Http.GetFromJsonAsync<OrderDto>(response.Headers.Location);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(("A-2001", 105.00m, "USD", customer.Address), (created.Number, created.Total, created.Currency, created.CustomerAddress));
        Assert.Equal(created.Lines, read!.Lines);
        Assert.Equal([80.00m, 25.00m], read.Lines.Select(l => l.Subtotal));
        Assert.Equal(new DateOnly(2026, 12, 2), read.ShippedOn);
    }

    [DockerFact]
    public async Task The_same_number_twice_for_one_customer_is_a_conflict()
    {
        var customer = await NewCustomerAsync();
        await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, "B-1", TwoLines));

        var again = await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, "b-1", TwoLines));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("Orders.NumberTaken", (await again.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
    }

    [DockerFact]
    public async Task An_order_without_products_or_for_nobody_is_refused()
    {
        var customer = await NewCustomerAsync();

        var empty = await Http.PostAsJsonAsync("/api/orders", Order(customer.Id));
        var nobody = await Http.PostAsJsonAsync("/api/orders", Order(Guid.NewGuid(), lines: TwoLines));
        var missing = await Http.GetAsync($"/api/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("Orders.NoLines", (await empty.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
        Assert.Equal(HttpStatusCode.NotFound, nobody.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [DockerFact]
    public async Task A_customer_address_is_unique_and_must_be_an_email()
    {
        var customer = await NewCustomerAsync();

        var again = await Http.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Other", customer.Address.ToUpperInvariant(), null));
        var notAnEmail = await Http.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Other", "not-an-email", null));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notAnEmail.StatusCode);
    }
}
