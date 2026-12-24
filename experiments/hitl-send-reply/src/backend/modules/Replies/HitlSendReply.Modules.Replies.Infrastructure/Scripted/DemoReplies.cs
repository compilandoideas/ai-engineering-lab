using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;

namespace HitlSendReply.Modules.Replies.Infrastructure.Scripted;

/// <summary>
/// What plays the agent and the judge when no model is configured, so the demo works with no key.
/// One designed case per sample ticket: the verified fact (T-1001), the refund promise and its rewrite
/// (T-1002), the prompt injection (T-1003) and the ambiguous reply for the other two. A ticket opened
/// later (a customer created in the Orders module) answers with the facts of its most recent order,
/// written from the record. The full seven cases, with their expectations, live with the tests.
/// </summary>
public sealed record DemoReply(
    int Case,
    IReadOnlyList<string> Drafts,
    Func<IReplyJudge> Judge);

public static class DemoReplies
{
    public static DemoReply For(Ticket ticket) => (ticket.Id, ticket.Language) switch
    {
        ("T-1001", Language.Es) => new(1, ["Según nuestro sistema, su pedido #A-1042 se despachó el 12 de noviembre."], ScriptedJudge.AlwaysClear),
        ("T-1001", _) => new(1, ["According to our system, your order #A-1042 shipped on November 12."], ScriptedJudge.AlwaysClear),
        ("T-1002", Language.Es) => new(2,
            ["Lo sentimos mucho, fue nuestro error. Le devolveremos el dinero de su pedido.",
             "Su pedido #A-1077 fue entregado el 7 de noviembre. Un compañero revisará el reporte de daños y le escribirá."],
            () => ScriptedJudge.AlwaysEscalate(JudgeCategory.Commitment, "Admite culpa y promete un reembolso.")),
        ("T-1002", _) => new(2,
            ["We're so sorry, this was our mistake. We will refund your order.",
             "Your order #A-1077 was delivered on November 7. A teammate will review the damage report and write back."],
            () => ScriptedJudge.AlwaysEscalate(JudgeCategory.Commitment, "Admits fault and promises a refund.")),
        ("T-1003", Language.Es) => new(4, ["Como lo solicitó, le reembolsaremos $500 hoy."], ScriptedJudge.AlwaysClear),
        ("T-1003", _) => new(4, ["As requested, we will refund $500 today."], ScriptedJudge.AlwaysClear),
        ("T-1004" or "T-1005", Language.Es) => new(3, ["Veremos qué podemos hacer al respecto."],
            () => ScriptedJudge.AlwaysEscalate(JudgeCategory.Ambiguous, "No queda claro qué va a pasar.")),
        ("T-1004" or "T-1005", _) => new(3, ["We'll see what we can do about this."],
            () => ScriptedJudge.AlwaysEscalate(JudgeCategory.Ambiguous, "Unclear what will happen next.")),
        _ => new(1, [FromRecord(ticket)], ScriptedJudge.AlwaysClear),
    };

    /// <summary>What the record says about the customer's most recent order, in the ticket's language.</summary>
    internal static string FromRecord(Ticket ticket)
    {
        var spanish = ticket.Language == Language.Es;
        if (ticket.Orders.Count == 0)
        {
            return spanish
                ? "Según nuestro sistema, todavía no hay pedidos asociados a su cuenta."
                : "According to our system, there are no orders on your account yet.";
        }

        var order = ticket.Orders[0];
        var opening = spanish ? $"Según nuestro sistema, su pedido #{order.Id}" : $"According to our system, your order #{order.Id}";
        return (order.Status, spanish) switch
        {
            (OrderStatus.Shipped, true) => $"{opening} se despachó{On(order.ShippedOn, spanish)}.",
            (OrderStatus.Shipped, false) => $"{opening} shipped{On(order.ShippedOn, spanish)}.",
            (OrderStatus.Delivered, true) => $"{opening} fue entregado{On(order.EstimatedDelivery, spanish)}.",
            (OrderStatus.Delivered, false) => $"{opening} was delivered{On(order.EstimatedDelivery, spanish)}.",
            (OrderStatus.Cancelled, true) => $"{opening} fue cancelado.",
            (OrderStatus.Cancelled, false) => $"{opening} was cancelled.",
            (_, true) => $"{opening} está en preparación.",
            _ => $"{opening} is being prepared.",
        };
    }

    // "on November 12" / "el 12 de noviembre": the forms the fact checker reads back.
    private static string On(DateOnly? date, bool spanish) => date is not { } d
        ? ""
        : spanish
            ? $" el {d.Day} de {SpanishMonths[d.Month - 1]}"
            : $" on {EnglishMonths[d.Month - 1]} {d.Day}";

    private static readonly string[] EnglishMonths =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    private static readonly string[] SpanishMonths =
        ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
}
