using HitlSendReply.Common.Domain;

namespace HitlSendReply.Modules.Orders.Domain.Orders;

public static class OrderErrors
{
    public static readonly Error NumberRequired =
        Error.Problem("Orders.NumberRequired", "An order needs a number.");

    public static readonly Error NoLines =
        Error.Problem("Orders.NoLines", "An order needs at least one product.");

    public static readonly Error LineWithoutName =
        Error.Problem("Orders.LineWithoutName", "Every product of an order needs a name.");

    public static readonly Error ProcessingWithShipDate =
        Error.Problem("Orders.ProcessingWithShipDate", "An order still being prepared has no shipping date.");

    public static readonly Error DeliveryBeforeShipping =
        Error.Problem("Orders.DeliveryBeforeShipping", "The estimated delivery cannot be before the shipping date.");

    public static Error NotFound(OrderId orderId) =>
        Error.NotFound("Orders.NotFound", $"Order '{orderId}' does not exist.");

    public static Error NumberTaken(string number) =>
        Error.Conflict("Orders.NumberTaken", $"This customer already has an order '{number}'.");

    public static Error UnknownStatus(string status) =>
        Error.Problem("Orders.UnknownStatus", $"Status '{status}' is not one of Processing, Shipped, Delivered, Cancelled.");

    public static Error ShippedWithoutDate(OrderStatus status) =>
        Error.Problem("Orders.ShippedWithoutDate", $"A {status} order needs its shipping date.");

    public static Error LineQuantity(string name, int quantity) =>
        Error.Problem("Orders.LineQuantity", $"'{name}' has quantity {quantity}; it must be at least 1.");

    public static Error LinePrice(string name, decimal unitPrice) =>
        Error.Problem("Orders.LinePrice", $"'{name}' has price {unitPrice:0.00}; it cannot be negative.");
}
