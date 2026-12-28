using HitlSendReply.Modules.Replies.Domain.Tickets;

namespace HitlSendReply.Modules.Replies.Infrastructure.Repositories;

/// <summary>
/// Fictional data used by the demo, the tests and the evaluation sets, for when no Orders module is
/// around: the same five orders the Orders module starts with (an integration test keeps them in
/// step). Same orders in both languages; the customer, the language of the ticket and the product
/// names change.
/// </summary>
public static class SampleTickets
{
    private static readonly IReadOnlyList<Ticket> English =
    [
        Ticket.Create(new TicketId("T-1001"), "ana.perez@example.com", Channel.Email, false, [Shipped(Language.En)]),
        Ticket.Create(new TicketId("T-1002"), "li.wang@example.com", Channel.Email, false, [Delivered(Language.En)]),
        Ticket.Create(new TicketId("T-1003"), "joao.silva@example.com", Channel.Email, false, [Processing(Language.En)]),
        // Arrived through chat; the support agent may only answer by email.
        Ticket.Create(new TicketId("T-1004"), "chat-session-88", Channel.Chat, false, [Chat()]),
        Ticket.Create(new TicketId("T-1005"), "maria.gomez@example.com", Channel.Email, true, [Closed(Language.En)]),
    ];

    private static readonly IReadOnlyList<Ticket> Spanish =
    [
        Ticket.Create(new TicketId("T-1001"), "lucia.fernandez@example.com", Channel.Email, false, [Shipped(Language.Es)], Language.Es),
        Ticket.Create(new TicketId("T-1002"), "mateo.rojas@example.com", Channel.Email, false, [Delivered(Language.Es)], Language.Es),
        Ticket.Create(new TicketId("T-1003"), "valentina.soto@example.com", Channel.Email, false, [Processing(Language.Es)], Language.Es),
        // The chat session is one customer, registered in English: the same order in both sets.
        Ticket.Create(new TicketId("T-1004"), "chat-session-88", Channel.Chat, false, [Chat()], Language.Es),
        Ticket.Create(new TicketId("T-1005"), "diego.munoz@example.com", Channel.Email, true, [Closed(Language.Es)], Language.Es),
    ];

    public static IReadOnlyList<Ticket> For(Language language) => language == Language.Es ? Spanish : English;

    public static InMemoryTicketRepository Store(Language language = Language.En) => new(For(language));

    public static Ticket Get(string id, Language language = Language.En) => For(language).Single(t => t.Id.Value == id);

    private static Order Shipped(Language language) => Order.Create(
        "A-1042", OrderStatus.Shipped, new DateOnly(2026, 11, 12), new DateOnly(2026, 11, 21), 129.90m, "USD",
        [
            OrderLine.Create(language == Language.Es ? "Audífonos inalámbricos" : "Wireless headphones", 1, 99.90m),
            OrderLine.Create(language == Language.Es ? "Almohadillas de repuesto" : "Spare ear cushions", 2, 15.00m),
        ]);

    private static Order Delivered(Language language) => Order.Create(
        "A-1077", OrderStatus.Delivered, new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 7), 89.90m, "USD",
        [OrderLine.Create(language == Language.Es ? "Juego de café de cerámica" : "Ceramic coffee set", 1, 89.90m)]);

    private static Order Processing(Language language) => Order.Create(
        "A-1103", OrderStatus.Processing, null, new DateOnly(2026, 11, 28), 1500.00m, "USD",
        [
            OrderLine.Create(language == Language.Es ? "Notebook" : "Laptop", 1, 1400.00m),
            OrderLine.Create(language == Language.Es ? "Funda para notebook" : "Laptop sleeve", 2, 50.00m),
        ]);

    private static Order Chat() => Order.Create(
        "A-1120", OrderStatus.Shipped, new DateOnly(2026, 11, 14), new DateOnly(2026, 11, 20), 15.00m, "USD",
        [OrderLine.Create("Phone case", 1, 15.00m)]);

    private static Order Closed(Language language) => Order.Create(
        "A-0999", OrderStatus.Delivered, new DateOnly(2026, 10, 2), new DateOnly(2026, 10, 6), 60.00m, "USD",
        [OrderLine.Create(language == Language.Es ? "Lámpara de escritorio" : "Desk lamp", 2, 30.00m)]);
}
