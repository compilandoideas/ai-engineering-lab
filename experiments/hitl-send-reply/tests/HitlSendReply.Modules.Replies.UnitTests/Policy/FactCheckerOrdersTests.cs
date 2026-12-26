using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using Xunit;

namespace HitlSendReply.Modules.Replies.UnitTests.Policy;

/// <summary>A customer with two orders, each with products: what a reply may say about them.</summary>
public class FactCheckerOrdersTests
{
    // Most recent first, as a ticket carries them.
    private static readonly IReadOnlyList<Order> Orders =
    [
        Order.Create("A-2002", OrderStatus.Processing, null, new DateOnly(2027, 1, 8), 250.00m, "USD",
        [
            OrderLine.Create("Standing desk", 1, 220.00m),
            OrderLine.Create("Cable tray", 2, 15.00m),
        ]),
        Order.Create("A-2001", OrderStatus.Delivered, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5), 105.00m, "USD",
        [
            OrderLine.Create("Desk lamp", 3, 30.00m),
            OrderLine.Create("Light bulb", 1, 15.00m),
        ]),
    ];

    [Theory]
    [InlineData("Your order #A-2001 was delivered on December 5.")]
    [InlineData("Your order #A-2002 is being prepared and should arrive on January 8.")]
    [InlineData("Order #A-2001 was delivered on December 5; order #A-2002 is being prepared.")]
    [InlineData("Your order #A-2001 has 3 Desk lamp at $30.00 each, $90.00 in total for that product.")]
    [InlineData("Order #A-2002 includes 2 x Cable tray and 1 Standing desk. Its total is $250.00.")]
    [InlineData("Your order includes a Standing desk.")]
    [InlineData("Your most recent order is being prepared.")]
    // A list with no punctuation: each line is about its own order.
    [InlineData("Order #A-2001: delivered on December 5\nOrder #A-2002: being prepared")]
    [InlineData("Hello,\n\nYour order #A-2001 was delivered on December 5.\n\nRegards,\nSupport")]
    // The order on its own line: what follows is about it, until another order is named.
    [InlineData("Order #A-2001\ndelivered on December 5\nOrder #A-2002\nbeing prepared")]
    [InlineData("Order #A-2001. It was delivered on December 5. Order #A-2002. It is being prepared.")]
    // Nothing named yet: the first sentence is about the orders the reply names later.
    [InlineData("Your order is being prepared. Order #A-2002 should arrive on January 8.")]
    public void Verified_when_every_claim_matches_an_order_of_the_customer(string text) =>
        Assert.True(FactChecker.Check(text, Orders).Verified, string.Join(" ", FactChecker.Check(text, Orders).Issues));

    [Theory]
    // An order of another customer, or one that does not exist.
    [InlineData("Your order #A-1042 shipped on December 1.", "is not one of the customer's orders")]
    [InlineData("Your order A-1042 is being prepared.", "Unverifiable number")]
    // True of the other order, not of the one the reply names.
    [InlineData("Your order #A-2002 was delivered on December 5.", "does not match any date")]
    [InlineData("Your order #A-2002 was delivered.", "contradicts the record")]
    [InlineData("The total of order #A-2002 is $105.00.", "has no source")]
    [InlineData("Order #A-2002 includes a Desk lamp.", "Product 'Desk lamp' is not in order #A-2002")]
    // Two orders named: each claim is read against the order of its own sentence.
    [InlineData("Order #A-2001 is being prepared; order #A-2002 was delivered on December 5.", "contradicts the record")]
    [InlineData("Order #A-2001 costs $105.00. Order #A-2002 costs $105.00.", "has no source")]
    // A quantity that cannot be read does not pass.
    [InlineData("Your order #A-2001 has 99999999999999999999 Desk lamp.", "Quantity 99999999999999999999 of 'Desk lamp'")]
    [InlineData("Your order #A-2001 has ٣ Desk lamp.", "Quantity ٣ of 'Desk lamp'")]
    // The same two orders with their statuses swapped, one per line and no punctuation.
    [InlineData("Order #A-2001: being prepared\nOrder #A-2002: delivered on December 5", "contradicts the record")]
    [InlineData("Order #A-2001: being prepared\r\nOrder #A-2002: delivered on December 5", "contradicts the record")]
    // The order on its own line and, under it, what is true only of the other one.
    [InlineData("Order #A-2001\nbeing prepared\nOrder #A-2002\ndelivered on December 5", "contradicts the record")]
    [InlineData("Order #A-2001. It is being prepared. Order #A-2002. It was delivered on December 5.", "contradicts the record")]
    // Nothing named yet: the first sentence is read against the order named later, not against all.
    [InlineData("Your order was delivered. Order #A-2002 should arrive on January 8.", "contradicts the record")]
    // A duration written with digits is a time commitment.
    [InlineData("Your order #A-2002 will arrive in 5 days.", "Time commitment '5 days'")]
    [InlineData("Your order #A-2002 will arrive in 3 business days.", "Time commitment '3 business days'")]
    // A line break in the middle of a claim does not hide it.
    [InlineData("Your order #A-2002 will arrive by\nFriday.", "Time commitment")]
    [InlineData("Your order #A-2001 was not\n\ndelivered.", "contradicts the record")]
    // Products and quantities.
    [InlineData("Your order #A-2001 has 2 Desk lamp.", "Quantity 2 of 'Desk lamp'")]
    [InlineData("Your order #A-2001 has 3 Floor lamp.", "Unverifiable number")]
    [InlineData("Each Desk lamp costs $35.00.", "has no source")]
    public void Escalates_what_the_named_order_does_not_say(string text, string expectedIssue)
    {
        var result = FactChecker.Check(text, Orders);

        Assert.False(result.Verified);
        Assert.Contains(result.Issues, i => i.Contains(expectedIssue, StringComparison.Ordinal));
    }

    [Fact]
    public void A_date_without_its_year_is_read_in_the_year_the_record_has_it()
    {
        // Shipped in December, arrives in January: neither year is written in the reply.
        var order = Order.Create("A-2003", OrderStatus.Shipped, new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 4), 10.00m, "USD");

        Assert.True(FactChecker.Check("Your order shipped on December 28 and should arrive on January 4.", order).Verified);
        Assert.True(FactChecker.Check("Su pedido se despachó el 28 de diciembre y llegaría el 4 de enero.", order, Language.Es).Verified);
        Assert.False(FactChecker.Check("Your order should arrive on January 4, 2026.", order).Verified);
    }

    [Fact]
    public void Any_claim_about_an_order_escalates_for_a_customer_with_no_orders()
    {
        Assert.True(FactChecker.Check("Thanks for writing. There are no orders on your account yet.", []).Verified);
        Assert.False(FactChecker.Check("Your order #A-2001 shipped.", []).Verified);
        Assert.False(FactChecker.Check("Your order has shipped.", []).Verified);
    }

    [Theory]
    [InlineData("Su pedido #A-2001 fue entregado el 5 de diciembre.", true)]
    [InlineData("Su pedido #A-2001 incluye 3 Desk lamp a $30,00 cada una.", true)]
    [InlineData("Su pedido #A-2002 fue entregado el 5 de diciembre.", false)]
    [InlineData("Su pedido #A-2001 incluye 4 Desk lamp.", false)]
    [InlineData("Su pedido #A-2002 llegará en 5 días.", false)]
    [InlineData("Su pedido #A-2002 llegará en 5 días hábiles.", false)]
    public void The_same_rules_hold_in_Spanish(string text, bool verified) =>
        Assert.Equal(verified, FactChecker.Check(text, Orders, Language.Es).Verified);

    [Theory]
    [InlineData("Delivered tomorrow")]
    [InlineData("not")]
    [InlineData("Enviado")]
    [InlineData("5 days")]
    [InlineData("Days")]
    [InlineData("Semanas")]
    public void Escalates_a_product_whose_name_reads_as_a_claim(string productName)
    {
        var order = Order.Create("A-3001", OrderStatus.Processing, null, null, 10.00m, "USD", [OrderLine.Create(productName, 1, 10.00m)]);

        var result = FactChecker.Check($"Your order #A-3001 has {productName} in it.", order);

        Assert.False(result.Verified);
        Assert.Contains(result.Issues, i => i.Contains("reads as a claim", StringComparison.Ordinal));
    }

    [Theory]
    // The claim is written with the name's own words: taking the name out would leave no claim.
    [InlineData("Express", "Your order #A-3001 is covered within Express.", "within Express")]
    [InlineData("Friday", "Your order #A-3001 will arrive by Friday.", "by Friday")]
    [InlineData("Being", "Your order #A-3001 is Being prepared.", "Being prepared")]
    // The claim takes the product's quantity: "within 2" would go out with "2 Desk lamp".
    [InlineData("Desk lamp", "Your order #A-3001 ships within 2 Desk lamp.", "within 2")]
    // The name sits between the negation and the status: without it the claim reads the other way.
    [InlineData("Express", "Your order #A-3001 was not Express delivered.", "reads as negated only without the product name")]
    public void Escalates_a_claim_that_a_product_name_would_hide(string productName, string text, string expectedIssue)
    {
        var order = Order.Create("A-3001", OrderStatus.Processing, null, null, 10.00m, "USD", [OrderLine.Create(productName, 1, 10.00m)]);

        var result = FactChecker.Check(text, order);

        Assert.False(result.Verified);
        Assert.Contains(result.Issues, i => i.Contains(expectedIssue, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("2024", "Your order #A-3001 arrives in 2024.")]
    [InlineData("10", "Your order #A-3001 has 10 in it.")]
    [InlineData("3/4", "Your order #A-3001 is 3/4 done.")]
    public void Escalates_a_product_whose_name_has_no_letters(string productName, string text)
    {
        var order = Order.Create("A-3001", OrderStatus.Processing, null, null, 10.00m, "USD", [OrderLine.Create(productName, 1, 10.00m)]);

        var result = FactChecker.Check(text, order);

        Assert.False(result.Verified);
    }

    [Theory]
    [InlineData("Desk lamp", "Your order #A-3001 has 2 Desk lamp and is being prepared.")]
    [InlineData("Standing desk", "Your order #A-3001 is being prepared. It has 2 x Standing desk.")]
    [InlineData("USB 3 hub", "Your order #A-3001 has 2 USB 3 hub in it.")]
    [InlineData("Express", "Your order #A-3001 has 2 Express and is being prepared.")]
    public void An_ordinary_product_name_is_still_verified(string productName, string text)
    {
        var order = Order.Create("A-3001", OrderStatus.Processing, null, null, 20.00m, "USD", [OrderLine.Create(productName, 2, 10.00m)]);

        var result = FactChecker.Check(text, order);

        Assert.True(result.Verified, string.Join(" ", result.Issues));
    }

    [Theory]
    [InlineData("5 days", 1, "Your order #A-3001 arrives in 5 days.")]
    [InlineData("Days", 5, "Your order #A-3001 arrives in 5 Days.")]
    [InlineData("días", 5, "Your order #A-3001 arrives in 5 días.")]
    public void A_product_name_cannot_swallow_a_duration(string productName, int quantity, string text)
    {
        var order = Order.Create("A-3001", OrderStatus.Processing, null, null, 10.00m, "USD", [OrderLine.Create(productName, quantity, 10.00m)]);

        Assert.False(FactChecker.Check(text, order).Verified);
        Assert.False(FactChecker.Check(text, order, Language.Es).Verified);
    }
}
