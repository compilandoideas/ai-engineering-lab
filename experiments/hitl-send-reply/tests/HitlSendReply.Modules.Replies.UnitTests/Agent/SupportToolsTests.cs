using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Scripted;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Agent;

/// <summary>What the agent can read: its ticket's customer's orders, and nothing of anyone else.</summary>
public class SupportToolsTests
{
    private static readonly Ticket TwoOrders = Ticket.Create(new TicketId("T-2001"), "camila.reyes@example.com", Channel.Email, false,
    [
        Order.Create("A-2002", OrderStatus.Processing, null, new DateOnly(2027, 1, 8), 250.00m, "USD",
            [OrderLine.Create("Standing desk", 1, 220.00m), OrderLine.Create("Cable tray", 2, 15.00m)]),
        Order.Create("A-2001", OrderStatus.Delivered, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), 105.00m, "USD",
            [OrderLine.Create("Desk lamp", 3, 30.00m), OrderLine.Create("Light bulb", 1, 15.00m)]),
    ]);

    // Reading needs no sender: these tests never send.
    private static SupportTools Tools(params Ticket[] tickets) => new(new InMemoryTicketRepository(tickets), sender: null!);

    [Fact]
    public async Task A_ticket_with_one_order_reads_as_before()
    {
        var text = await Tools(SampleTickets.Get("T-1001")).GetTicket("T-1001");

        Assert.Equal(
            "Ticket T-1001. Reply language: English. Order #A-1042. Status: Shipped. Shipped on: 2026-11-12. Estimated delivery: 2026-11-21. Total: 129.90 USD.",
            text);
    }

    [Fact]
    public async Task A_ticket_of_a_known_customer_reads_with_their_name()
    {
        var named = TwoOrders.WithCustomer("Camila Reyes", TwoOrders.Orders);

        var text = await Tools(named).GetTicket("T-2001");

        Assert.StartsWith("Ticket T-2001. Customer name: Camila Reyes. Reply language: English.", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_ticket_lists_every_order_of_its_customer_without_products()
    {
        var text = await Tools(TwoOrders).GetTicket("T-2001");

        Assert.Contains("The customer has 2 orders, most recent first:", text, StringComparison.Ordinal);
        Assert.Contains("Order #A-2002. Status: Processing. Shipped on: not shipped.", text, StringComparison.Ordinal);
        Assert.Contains("Order #A-2001. Status: Delivered.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Desk lamp", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_order_reads_with_its_products_and_only_inside_its_ticket()
    {
        var tools = Tools(TwoOrders, SampleTickets.Get("T-1001"));

        var order = await tools.GetOrder("T-2001", "#a-2001");
        var foreign = await tools.GetOrder("T-2001", "A-1042");

        Assert.Contains("Products: 3 x Desk lamp at 30.00 each (subtotal 90.00); 1 x Light bulb at 15.00 each (subtotal 15.00).", order, StringComparison.Ordinal);
        Assert.Equal("Order A-1042 is not one of the orders of ticket T-2001.", foreign);
        Assert.Equal("Ticket T-9999 not found.", await tools.GetOrder("T-9999", "A-2001"));
    }

    [Fact]
    public async Task A_customer_without_orders_reads_as_such()
    {
        var text = await Tools(Ticket.Create(new TicketId("T-2002"), "new@example.com", Channel.Email, false, [])).GetTicket("T-2002");

        Assert.Equal("Ticket T-2002. Reply language: English. The customer has no orders.", text);
    }

    public static TheoryData<OrderStatus, DateOnly?, DateOnly?> Records => new()
    {
        { OrderStatus.Processing, null, new DateOnly(2027, 1, 8) },
        { OrderStatus.Processing, null, null },
        { OrderStatus.Shipped, new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 4) },
        { OrderStatus.Delivered, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5) },
        { OrderStatus.Delivered, new DateOnly(2026, 12, 1), null },
        { OrderStatus.Cancelled, null, null },
    };

    [Theory]
    [MemberData(nameof(Records))]
    public void Without_a_model_a_new_ticket_answers_from_the_record_and_the_answer_verifies(OrderStatus status, DateOnly? shippedOn, DateOnly? estimatedDelivery)
    {
        foreach (var language in new[] { Language.En, Language.Es })
        {
            var order = Order.Create("A-2001", status, shippedOn, estimatedDelivery, 105.00m, "USD", [OrderLine.Create("Desk lamp", 3, 30.00m)]);
            var ticket = Ticket.Create(new TicketId("T-2001"), "camila.reyes@example.com", Channel.Email, false, [order], language);

            var demo = DemoReplies.For(ticket);
            var draft = Assert.Single(demo.Drafts);

            Assert.Contains("#A-2001", draft, StringComparison.Ordinal);
            var facts = FactChecker.Check(draft, ticket.Orders, language);
            Assert.True(facts.Verified, $"{draft} → {string.Join(" ", facts.Issues)}");
        }
    }

    [Fact]
    public void Without_a_model_a_customer_with_no_orders_is_told_so()
    {
        var ticket = Ticket.Create(new TicketId("T-2002"), "new@example.com", Channel.Email, false, [], Language.Es);

        var draft = Assert.Single(DemoReplies.For(ticket).Drafts);

        Assert.Equal("Según nuestro sistema, todavía no hay pedidos asociados a su cuenta.", draft);
        Assert.True(FactChecker.Check(draft, ticket.Orders, Language.Es).Verified);
    }

    [Fact]
    public async Task A_run_opened_for_one_ticket_reads_and_sends_nothing_of_another()
    {
        var other = SampleTickets.Get("T-1001");
        var runs = new InMemoryRunRepository();
        var tools = new SupportTools(new InMemoryTicketRepository([TwoOrders, other]), sender: null!, runs, runTicketId: new TicketId("T-2001"));

        var ticket = await tools.GetTicket("T-1001");
        var order = await tools.GetOrder("t-1001", "A-1042");
        var sent = await tools.SendReply("T-1001", "Your order shipped.");
        var own = await tools.GetTicket("t-2001");

        Assert.Equal("Ticket T-1001 is not the ticket of this conversation.", ticket);
        Assert.Equal("Ticket t-1001 is not the ticket of this conversation.", order);
        Assert.Equal("Ticket T-1001 is not the ticket of this conversation.", sent);
        Assert.StartsWith("Ticket T-2001.", own, StringComparison.Ordinal);
    }
}
