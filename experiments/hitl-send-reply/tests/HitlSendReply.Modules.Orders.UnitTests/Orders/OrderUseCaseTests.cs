using HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;
using HitlSendReply.Modules.Orders.Application.Customers.ListCustomers;
using HitlSendReply.Modules.Orders.Application.Orders.CreateOrder;
using HitlSendReply.Modules.Orders.Application.Orders.GetOrder;
using HitlSendReply.Modules.Orders.Application.Orders.ListOrders;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;
using HitlSendReply.Modules.Orders.Infrastructure.Repositories;
using HitlSendReply.Modules.Orders.Infrastructure.Seeding;
using Xunit;

namespace HitlSendReply.Modules.Orders.UnitTests.Orders;

/// <summary>The use cases on the in-memory stores, which start with the sample customers and orders.</summary>
public class OrderUseCaseTests
{
    private static readonly CustomerId Ana = SampleOrders.CustomerIdOf("ana.perez@example.com");

    private readonly InMemoryCustomerRepository _customers = new();
    private readonly InMemoryOrderRepository _orders = new();

    private static CreateOrderLine[] TwoLines => [new("Mechanical keyboard", 1, 80.00m), new("Keycap set", 2, 12.50m)];

    private Task<Common.Domain.Result<Contracts.Orders.OrderDto>> CreateOrder(
        CustomerId customerId, string? number = null, string status = "Processing", DateOnly? shippedOn = null, params CreateOrderLine[] lines) =>
        new CreateOrderCommandHandler(_customers, _orders, TimeProvider.System)
            .Handle(new CreateOrderCommand(customerId, number, status, shippedOn, null, lines), CancellationToken.None);

    [Fact]
    public async Task The_stores_start_with_the_sample_customers_and_their_orders()
    {
        var customers = (await new ListCustomersQueryHandler(_customers).Handle(new ListCustomersQuery(), CancellationToken.None)).Value;
        var orders = (await new ListOrdersQueryHandler(_customers, _orders).Handle(new ListOrdersQuery(), CancellationToken.None)).Value;

        Assert.Equal(9, customers.Count);
        Assert.Equal(9, orders.Count);
        var shipped = Assert.Single(orders, o => o is { Number: "A-1042", CustomerAddress: "ana.perez@example.com" });
        Assert.Equal((129.90m, "Shipped", 2), (shipped.Total, shipped.Status, shipped.Lines.Count));
    }

    [Fact]
    public async Task The_same_order_number_exists_once_per_language_each_with_its_customer()
    {
        var orders = (await new ListOrdersQueryHandler(_customers, _orders).Handle(new ListOrdersQuery(), CancellationToken.None)).Value;

        Assert.Equal(["ana.perez@example.com", "lucia.fernandez@example.com"],
            orders.Where(o => o.Number == "A-1042").Select(o => o.CustomerAddress).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task An_order_is_created_with_its_products_and_the_next_free_number()
    {
        var first = await CreateOrder(Ana, lines: TwoLines);
        var second = await CreateOrder(Ana, lines: TwoLines);

        Assert.Equal(("A-2001", 105.00m, "USD", "Ana Perez"), (first.Value.Number, first.Value.Total, first.Value.Currency, first.Value.CustomerName));
        Assert.Equal(["Mechanical keyboard", "Keycap set"], first.Value.Lines.Select(l => l.Name));
        Assert.Equal("A-2002", second.Value.Number);

        var read = await new GetOrderQueryHandler(_customers, _orders).Handle(new GetOrderQuery(new OrderId(first.Value.Id)), CancellationToken.None);
        Assert.Equal(first.Value.Lines, read.Value.Lines);
    }

    [Fact]
    public async Task A_number_can_repeat_across_customers_but_not_within_one()
    {
        var li = SampleOrders.CustomerIdOf("li.wang@example.com");

        Assert.Equal("Orders.NumberTaken", (await CreateOrder(Ana, "a-1042", lines: TwoLines)).Error.Code);
        Assert.Equal("A-1042", (await CreateOrder(li, "A-1042", lines: TwoLines)).Value.Number);
    }

    [Fact]
    public async Task An_order_for_an_unknown_customer_is_not_found() =>
        Assert.Equal("Customers.NotFound", (await CreateOrder(CustomerId.New(), lines: TwoLines)).Error.Code);

    [Fact]
    public async Task An_unknown_status_and_a_bad_line_are_refused()
    {
        Assert.Equal("Orders.UnknownStatus", (await CreateOrder(Ana, status: "Lost", lines: TwoLines)).Error.Code);
        Assert.Equal("Orders.UnknownStatus", (await CreateOrder(Ana, status: "7", lines: TwoLines)).Error.Code);
        Assert.Equal("Orders.NoLines", (await CreateOrder(Ana)).Error.Code);
        Assert.Equal("Orders.LineQuantity", (await CreateOrder(Ana, lines: [new("Keycap set", 0, 12.50m)])).Error.Code);
        Assert.Equal("Orders.ShippedWithoutDate", (await CreateOrder(Ana, status: "shipped", lines: TwoLines)).Error.Code);
    }

    [Fact]
    public async Task The_orders_of_one_customer_are_listed_newest_first()
    {
        await CreateOrder(Ana, lines: TwoLines);

        var mine = (await new ListOrdersQueryHandler(_customers, _orders).Handle(new ListOrdersQuery(Ana), CancellationToken.None)).Value;
        var unknown = await new ListOrdersQueryHandler(_customers, _orders).Handle(new ListOrdersQuery(CustomerId.New()), CancellationToken.None);

        Assert.Equal(["A-2001", "A-1042"], mine.Select(o => o.Number));
        Assert.Equal("Customers.NotFound", unknown.Error.Code);
    }

    [Fact]
    public async Task A_customer_is_created_once_per_address()
    {
        var handler = new CreateCustomerCommandHandler(_customers, TimeProvider.System);

        var created = await handler.Handle(new CreateCustomerCommand("Camila Reyes", "Camila.Reyes@example.com", "es"), CancellationToken.None);
        var again = await handler.Handle(new CreateCustomerCommand("Other", "camila.reyes@EXAMPLE.com", null), CancellationToken.None);
        var sample = await handler.Handle(new CreateCustomerCommand("Ana", "ana.perez@example.com", null), CancellationToken.None);

        Assert.Equal(("Camila Reyes", "camila.reyes@example.com", "es"), (created.Value.Name, created.Value.Address, created.Value.Language));
        Assert.Equal("Customers.AddressTaken", again.Error.Code);
        Assert.Equal("Customers.AddressTaken", sample.Error.Code);
    }
}
