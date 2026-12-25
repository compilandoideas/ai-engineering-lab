using HitlSendReply.Web.Client.Orders;
using Xunit;

namespace HitlSendReply.Web.UnitTests.Orders;

/// <summary>The order being written in the dialog: what it adds up to and when it can be sent.</summary>
public class OrderDraftTests
{
    private static OrderDraft Draft(params (string Name, int Quantity, decimal Price)[] lines)
    {
        var draft = new OrderDraft { CustomerId = Guid.NewGuid() };
        draft.Lines.Clear();

        foreach (var (name, quantity, price) in lines)
        {
            draft.Lines.Add(new OrderDraftLine { Name = name, Quantity = quantity, UnitPrice = price });
        }

        return draft;
    }

    [Fact]
    public void The_total_adds_up_as_products_are_written_and_ignores_rows_without_a_name()
    {
        var draft = Draft(("Desk lamp", 3, 30.00m), ("Light bulb", 1, 15.00m), ("", 4, 99.00m));

        Assert.Equal(105.00m, draft.Total);
        Assert.Equal(2, draft.Products.Count);

        draft.Lines[0].Quantity = 1;

        Assert.Equal(45.00m, draft.Total);
    }

    [Fact]
    public void It_cannot_be_sent_without_a_customer_or_without_a_product()
    {
        var draft = new OrderDraft();
        Assert.Equal(OrderDraftProblem.NoCustomer, draft.Problem);

        draft.CustomerId = Guid.NewGuid();
        Assert.Equal(OrderDraftProblem.NoProducts, draft.Problem);

        draft.Lines[0].Name = "Desk lamp";
        Assert.Null(draft.Problem);
    }

    [Theory]
    [InlineData("Processing", false)]
    [InlineData("Shipped", true)]
    [InlineData("Delivered", true)]
    [InlineData("Cancelled", false)]
    public void A_shipped_or_delivered_order_needs_its_shipping_date(string status, bool needsDate)
    {
        var draft = Draft(("Desk lamp", 1, 30.00m));
        draft.Status = status;

        Assert.Equal(needsDate ? OrderDraftProblem.NoShipDate : null, draft.Problem);

        draft.ShippedOn = new DateOnly(2026, 12, 20);
        Assert.Null(draft.Problem);
    }

    [Fact]
    public void Removing_the_last_row_leaves_an_empty_one_to_write_in()
    {
        var draft = Draft(("Desk lamp", 1, 30.00m));

        draft.RemoveLine(draft.Lines[0]);

        Assert.Equal("", Assert.Single(draft.Lines).Name);
        Assert.Equal(OrderDraftProblem.NoProducts, draft.Problem);
    }

    [Fact]
    public void The_request_carries_only_named_products_and_no_shipping_date_for_an_order_being_prepared()
    {
        var draft = Draft((" Desk lamp ", 3, 30.00m), ("", 1, 0m));
        draft.Number = "  ";
        draft.ShippedOn = new DateOnly(2026, 12, 20); // typed, then the status went back to Processing
        draft.EstimatedDelivery = new DateOnly(2027, 1, 8);

        var request = draft.ToRequest();

        Assert.Null(request.Number);
        Assert.Null(request.ShippedOn);
        Assert.Equal(("Processing", new DateOnly(2027, 1, 8)), (request.Status, request.EstimatedDelivery));
        var line = Assert.Single(request.Lines);
        Assert.Equal(("Desk lamp", 3, 30.00m), (line.Name, line.Quantity, line.UnitPrice));
    }
}
