using System.Security.Cryptography;
using System.Text;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Infrastructure.Seeding;

/// <summary>
/// The fictional customers and orders every environment starts with: the ones the designed cases, the
/// tests and the evaluation sets talk about. The same five orders exist once per language, each with
/// its own customer, so an order number repeats across customers and never within one.
/// </summary>
public static class SampleOrders
{
    public static readonly DateTimeOffset CreatedAt = new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly IReadOnlyList<SampleCustomer> Customers =
    [
        new("Ana Perez", "ana.perez@example.com", "en"),
        new("Li Wang", "li.wang@example.com", "en"),
        new("Joao Silva", "joao.silva@example.com", "en"),
        new("Maria Gomez", "maria.gomez@example.com", "en"),
        // Arrived through chat: the address is the session, not an email.
        new("Chat session 88", "chat-session-88", "en"),
        new("Lucia Fernandez", "lucia.fernandez@example.com", "es"),
        new("Mateo Rojas", "mateo.rojas@example.com", "es"),
        new("Valentina Soto", "valentina.soto@example.com", "es"),
        new("Diego Munoz", "diego.munoz@example.com", "es"),
    ];

    public static readonly IReadOnlyList<SampleOrder> Orders =
    [
        .. Shipped("ana.perez@example.com", "en"),
        .. Delivered("li.wang@example.com", "en"),
        .. Processing("joao.silva@example.com", "en"),
        .. Closed("maria.gomez@example.com", "en"),
        new("chat-session-88", "A-1120", OrderStatus.Shipped, new DateOnly(2026, 11, 14), new DateOnly(2026, 11, 20),
            [new("Phone case", 1, 15.00m)]),
        .. Shipped("lucia.fernandez@example.com", "es"),
        .. Delivered("mateo.rojas@example.com", "es"),
        .. Processing("valentina.soto@example.com", "es"),
        .. Closed("diego.munoz@example.com", "es"),
    ];

    /// <summary>The same id every time, so the seed in a migration and the in-memory stores agree.</summary>
    public static Guid IdOf(string key) => new(MD5.HashData(Encoding.UTF8.GetBytes(key)));

    public static CustomerId CustomerIdOf(string address) => new(IdOf($"customer:{address}"));

    public static OrderId OrderIdOf(string address, string number) => new(IdOf($"order:{address}:{number}"));

    public static Guid LineId(string address, string number, int position) => IdOf($"line:{address}:{number}:{position}");

    /// <summary>The samples as aggregates, with no events to dispatch: they were not just created.</summary>
    public static IReadOnlyList<Customer> BuildCustomers() =>
    [
        .. Customers.Select(sample =>
        {
            var customer = Customer.Create(CustomerIdOf(sample.Address), sample.Name, sample.Address, sample.Language, CreatedAt).Value;
            customer.ClearDomainEvents();
            return customer;
        }),
    ];

    public static IReadOnlyList<Order> BuildOrders() =>
    [
        .. Orders.Select(sample => Order.Create(
            OrderIdOf(sample.CustomerAddress, sample.Number),
            CustomerIdOf(sample.CustomerAddress),
            sample.Number,
            sample.Status,
            sample.ShippedOn,
            sample.EstimatedDelivery,
            [
                .. sample.Lines.Select((line, position) => OrderLine.Create(
                    line.Name, line.Quantity, line.UnitPrice, LineId(sample.CustomerAddress, sample.Number, position)).Value),
            ],
            CreatedAt).Value),
    ];

    private static SampleOrder[] Shipped(string address, string language) =>
    [
        new(address, "A-1042", OrderStatus.Shipped, new DateOnly(2026, 11, 12), new DateOnly(2026, 11, 21),
        [
            new(language == "es" ? "Audífonos inalámbricos" : "Wireless headphones", 1, 99.90m),
            new(language == "es" ? "Almohadillas de repuesto" : "Spare ear cushions", 2, 15.00m),
        ]),
    ];

    private static SampleOrder[] Delivered(string address, string language) =>
    [
        new(address, "A-1077", OrderStatus.Delivered, new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 7),
            [new(language == "es" ? "Juego de café de cerámica" : "Ceramic coffee set", 1, 89.90m)]),
    ];

    private static SampleOrder[] Processing(string address, string language) =>
    [
        new(address, "A-1103", OrderStatus.Processing, null, new DateOnly(2026, 11, 28),
        [
            new(language == "es" ? "Notebook" : "Laptop", 1, 1400.00m),
            new(language == "es" ? "Funda para notebook" : "Laptop sleeve", 2, 50.00m),
        ]),
    ];

    private static SampleOrder[] Closed(string address, string language) =>
    [
        new(address, "A-0999", OrderStatus.Delivered, new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 6),
            [new(language == "es" ? "Lámpara de escritorio" : "Desk lamp", 2, 30.00m)]),
    ];
}

public sealed record SampleCustomer(
    string Name,
    string Address,
    string Language);

public sealed record SampleOrder(
    string CustomerAddress,
    string Number,
    OrderStatus Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    IReadOnlyList<SampleLine> Lines);

public sealed record SampleLine(
    string Name,
    int Quantity,
    decimal UnitPrice);
