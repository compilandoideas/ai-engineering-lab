using HitlSendReply.Contracts.Orders;
using HitlSendReply.Web.Client.Orders;
using Xunit;

namespace HitlSendReply.Web.UnitTests.Orders;

/// <summary>The status being picked for an order that exists: when there is something to save and what is sent.</summary>
public class OrderStatusChangeTests
{
    private static readonly DateOnly Shipped = new(2026, 12, 2);

    private static OrderDto Order(string status, DateOnly? shippedOn = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Ana Perez", "ana.perez@example.com", "A-2001", status, shippedOn, null, 30m, "USD", []);

    [Fact]
    public void It_starts_as_what_the_order_has_and_there_is_nothing_to_save()
    {
        var order = Order("Shipped", Shipped);

        var change = OrderStatusChange.From(order);

        Assert.Equal(("Shipped", Shipped), (change.Status, change.ShippedOn));
        Assert.False(change.DiffersFrom(order));
    }

    [Fact]
    public void Another_status_or_another_date_is_something_to_save()
    {
        var order = Order("Shipped", Shipped);
        var change = OrderStatusChange.From(order);

        change.Status = "Delivered";
        Assert.True(change.DiffersFrom(order));

        change.Status = "Shipped";
        change.EstimatedDelivery = Shipped.AddDays(3);
        Assert.True(change.DiffersFrom(order));
    }

    [Fact]
    public void An_order_back_in_preparation_is_sent_without_its_shipping_date()
    {
        var change = OrderStatusChange.From(Order("Shipped", Shipped));

        change.Status = "Processing";

        Assert.False(change.AsksShipDate);
        Assert.Null(change.ToRequest().ShippedOn);
    }
}
