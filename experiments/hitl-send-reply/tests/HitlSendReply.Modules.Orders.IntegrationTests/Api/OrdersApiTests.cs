using System.Net;
using System.Net.Http.Json;
using HitlSendReply.Common.Application.Exceptions;
using HitlSendReply.Contracts.Demo;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Orders;
using HitlSendReply.Modules.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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

    // The typed ids changed no column: the tables are the ones the last migration left.
    [DockerFact]
    public async Task The_model_matches_the_last_migration()
    {
        await using var db = await api.Contexts.CreateDbContextAsync();

        Assert.False(db.Database.HasPendingModelChanges());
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

    [DockerFact]
    public async Task An_order_changes_status_and_is_read_back_with_it()
    {
        var customer = await NewCustomerAsync();
        var created = await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, lines: TwoLines));
        var order = (await created.Content.ReadFromJsonAsync<OrderDto>())!;

        var response = await Http.PutAsJsonAsync($"/api/orders/{order.Id}/status",
            new ChangeOrderStatusRequest("Delivered", new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 6)));
        var read = await Http.GetFromJsonAsync<OrderDto>($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(("Delivered", new DateOnly(2026, 12, 6)), (read!.Status, read.EstimatedDelivery));
        Assert.Equal(order.Lines, read.Lines);
    }

    [DockerFact]
    public async Task A_change_of_status_that_read_the_order_before_another_change_is_refused()
    {
        // Two people open the same order and both change it: the second would write over the first.
        var customer = await NewCustomerAsync();
        var created = await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, lines: TwoLines));
        var id = new OrderId((await created.Content.ReadFromJsonAsync<OrderDto>())!.Id);
        var orders = api.Services.GetRequiredService<IOrderRepository>();
        var first = (await orders.FindAsync(id))!;
        var second = (await orders.FindAsync(id))!;

        first.ChangeStatus(OrderStatus.Delivered, new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 6));
        await orders.SaveStatusAsync(first);
        second.ChangeStatus(OrderStatus.Cancelled, null, null);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => orders.SaveStatusAsync(second));

        var read = await Http.GetFromJsonAsync<OrderDto>($"/api/orders/{id}");
        Assert.Equal("Delivered", read!.Status);
    }

    [DockerFact]
    public async Task A_change_of_status_without_its_date_or_to_no_status_or_of_no_order_is_refused()
    {
        var customer = await NewCustomerAsync();
        var created = await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, lines: TwoLines));
        var order = (await created.Content.ReadFromJsonAsync<OrderDto>())!;

        var noDate = await Http.PutAsJsonAsync($"/api/orders/{order.Id}/status", new ChangeOrderStatusRequest("Delivered", null, null));
        var noStatus = await Http.PutAsJsonAsync($"/api/orders/{order.Id}/status", new ChangeOrderStatusRequest("Lost", null, null));
        var nobody = await Http.PutAsJsonAsync($"/api/orders/{Guid.NewGuid()}/status", new ChangeOrderStatusRequest("Cancelled", null, null));
        var read = await Http.GetFromJsonAsync<OrderDto>($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, noDate.StatusCode);
        Assert.Equal("Orders.ShippedWithoutDate", (await noDate.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
        Assert.Equal(HttpStatusCode.BadRequest, noStatus.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, nobody.StatusCode);
        Assert.Equal("Shipped", read!.Status);
    }

    private static HttpRequestMessage Reset(bool withHeader = true)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/{DemoReset.ApiRoute}");

        if (withHeader)
            request.Headers.Add(DemoReset.Header, DemoReset.HeaderValue);

        return request;
    }

    [DockerFact]
    public async Task A_demo_reset_leaves_only_the_samples_as_they_were_written()
    {
        var customer = await NewCustomerAsync();
        await Http.PostAsJsonAsync("/api/orders", Order(customer.Id, lines: TwoLines));
        var samples = await Http.GetFromJsonAsync<List<CustomerDto>>("/api/customers");
        var ana = samples!.Single(c => c.Address == "ana.perez@example.com");
        var hers = (await Http.GetFromJsonAsync<List<OrderDto>>($"/api/customers/{ana.Id}/orders"))!.Single();
        await Http.PutAsJsonAsync($"/api/orders/{hers.Id}/status", new ChangeOrderStatusRequest("Cancelled", null, null));

        var refused = await Http.SendAsync(Reset(withHeader: false));
        var stillThere = await Http.GetFromJsonAsync<List<CustomerDto>>("/api/customers");
        var reset = await Http.SendAsync(Reset());
        var customers = await Http.GetFromJsonAsync<List<CustomerDto>>("/api/customers");
        var orders = await Http.GetFromJsonAsync<List<OrderDto>>("/api/orders");

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains(stillThere!, c => c.Id == customer.Id);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.DoesNotContain(customers!, c => c.Id == customer.Id);
        Assert.Equal(9, customers!.Count);
        Assert.Equal("Shipped", orders!.Single(o => o.Id == hers.Id).Status);
        Assert.All(orders!, o => Assert.NotEmpty(o.Lines));
    }

    [DockerFact]
    public async Task Outside_development_there_is_no_demo_reset()
    {
        using var production = api.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

        var response = await production.CreateClient().SendAsync(Reset());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
