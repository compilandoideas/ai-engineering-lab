using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;
using Xunit;

namespace HitlSendReply.Modules.Orders.UnitTests.Orders;

/// <summary>The order aggregate on its own: what it accepts and what it computes.</summary>
public class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Shipped = new(2026, 12, 2);

    private static OrderLine Line(string name, int quantity, decimal unitPrice) => OrderLine.Create(name, quantity, unitPrice).Value;

    private static Common.Domain.Result<Order> Create(
        OrderStatus status = OrderStatus.Processing,
        DateOnly? shippedOn = null,
        DateOnly? estimatedDelivery = null,
        string number = "A-2001",
        params OrderLine[] lines) =>
        Order.Create(OrderId.New(), CustomerId.New(), number, status, shippedOn, estimatedDelivery,
            lines.Length == 0 ? [Line("Desk lamp", 1, 30.00m)] : lines, Now);

    [Fact]
    public void The_total_is_the_sum_of_the_lines()
    {
        var order = Create(lines: [Line("Wireless headphones", 1, 99.90m), Line("Spare ear cushions", 2, 15.00m)]).Value;

        Assert.Equal(129.90m, order.Total);
        Assert.Equal([99.90m, 30.00m], order.Lines.Select(l => l.Subtotal));
    }

    [Fact]
    public void Lines_keep_the_order_they_were_written_in()
    {
        var order = Create(lines: [Line("B", 1, 1m), Line("A", 1, 1m), Line("C", 1, 1m)]).Value;

        Assert.Equal(["B", "A", "C"], order.Lines.Select(l => l.Name));
        Assert.Equal([0, 1, 2], order.Lines.Select(l => l.Position));
    }

    [Fact]
    public void The_number_is_trimmed_and_upper_case() =>
        Assert.Equal("A-2001", Create(number: " a-2001 ").Value.Number);

    [Fact]
    public void An_order_needs_at_least_one_product() =>
        Assert.Equal("Orders.NoLines", Order.Create(OrderId.New(), CustomerId.New(), "A-2001", OrderStatus.Processing, null, null, [], Now).Error.Code);

    [Fact]
    public void An_order_needs_a_number() =>
        Assert.Equal("Orders.NumberRequired", Create(number: " ").Error.Code);

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public void An_order_on_its_way_or_arrived_needs_its_shipping_date(OrderStatus status)
    {
        Assert.Equal("Orders.ShippedWithoutDate", Create(status).Error.Code);
        Assert.True(Create(status, Shipped).IsSuccess);
    }

    [Fact]
    public void An_order_still_being_prepared_has_no_shipping_date() =>
        Assert.Equal("Orders.ProcessingWithShipDate", Create(OrderStatus.Processing, Shipped).Error.Code);

    [Fact]
    public void A_cancelled_order_may_or_may_not_have_left()
    {
        Assert.True(Create(OrderStatus.Cancelled).IsSuccess);
        Assert.True(Create(OrderStatus.Cancelled, Shipped).IsSuccess);
    }

    [Fact]
    public void The_delivery_is_not_before_the_shipping() =>
        Assert.Equal("Orders.DeliveryBeforeShipping", Create(OrderStatus.Shipped, Shipped, Shipped.AddDays(-1)).Error.Code);

    [Theory]
    [InlineData("", 1, 10, "Orders.LineWithoutName")]
    [InlineData("Lamp", 0, 10, "Orders.LineQuantity")]
    [InlineData("Lamp", 1, -1, "Orders.LinePrice")]
    public void A_line_needs_a_name_a_quantity_and_a_price(string name, int quantity, int unitPrice, string error) =>
        Assert.Equal(error, OrderLine.Create(name, quantity, unitPrice).Error.Code);

    [Fact]
    public void A_free_product_is_a_valid_line() =>
        Assert.Equal(0m, OrderLine.Create("Gift sticker", 3, 0m).Value.Subtotal);

    [Fact]
    public void An_order_moves_on_with_its_dates()
    {
        var order = Create().Value;

        var changed = order.ChangeStatus(OrderStatus.Delivered, Shipped, Shipped.AddDays(4));

        Assert.True(changed.IsSuccess);
        Assert.Equal((OrderStatus.Delivered, Shipped, Shipped.AddDays(4)), (order.Status, order.ShippedOn, order.EstimatedDelivery));
    }

    [Theory]
    [InlineData(OrderStatus.Shipped, false, 0, "Orders.ShippedWithoutDate")]
    [InlineData(OrderStatus.Delivered, false, 0, "Orders.ShippedWithoutDate")]
    [InlineData(OrderStatus.Processing, true, 0, "Orders.ProcessingWithShipDate")]
    [InlineData(OrderStatus.Shipped, true, -1, "Orders.DeliveryBeforeShipping")]
    public void A_change_of_status_follows_the_rules_of_a_new_order_and_changes_nothing_when_refused(
        OrderStatus status, bool shipped, int deliveryAfterDays, string error)
    {
        var order = Create().Value;

        var changed = order.ChangeStatus(status, shipped ? Shipped : null, deliveryAfterDays == 0 ? null : Shipped.AddDays(deliveryAfterDays));

        Assert.Equal(error, changed.Error.Code);
        Assert.Equal((OrderStatus.Processing, null, null), (order.Status, order.ShippedOn, order.EstimatedDelivery));
    }

    [Fact]
    public void A_shipped_order_can_go_back_to_being_prepared_without_its_date()
    {
        var order = Create(OrderStatus.Shipped, Shipped).Value;

        Assert.True(order.ChangeStatus(OrderStatus.Processing, null, null).IsSuccess);
        Assert.Null(order.ShippedOn);
    }
}
