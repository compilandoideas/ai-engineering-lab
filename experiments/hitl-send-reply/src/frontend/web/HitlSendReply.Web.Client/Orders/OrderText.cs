using System.Globalization;
using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Web.Client.Orders;

/// <summary>How an order is written in a line of a list: its products and its money.</summary>
public static class OrderText
{
    /// <summary>"Sneakers, 2 × Socks".</summary>
    public static string Products(OrderDto order) =>
        string.Join(", ", order.Lines.Select(l => l.Quantity == 1 ? l.Name : $"{l.Quantity} × {l.Name}"));

    public static string Money(decimal amount, string language) =>
        amount.ToString("N2", CultureInfo.GetCultureInfo(language == "es" ? "es-CL" : "en-US"));
}
