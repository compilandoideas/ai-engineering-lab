using System.Text.RegularExpressions;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Domain.Services;

/// <summary>
/// Extracts the claims a reply makes about the order (order id, dates, amounts, status, time
/// commitments) and compares them with the system of record. It does not trust the model to
/// declare its claims. Anything it cannot extract or verify is an issue, which sends the draft
/// to a human.
/// </summary>
/// <remarks>
/// Deliberately narrow: it checks that a stated value exists in the record, not that it is
/// attached to the right field ("shipped on" vs "arrives on"). That gap is documented as a limitation.
/// </remarks>
public static class FactChecker
{
    public static FactCheckResult Check(string text, Order order, Language language = Language.En)
    {
        var rules = ClaimPatterns.For(language);
        var issues = new List<string>();
        var masked = text;

        masked = Consume(masked, ClaimPatterns.OrderRef, m =>
        {
            if (!string.Equals(m.Groups["id"].Value, order.Id, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add($"Order reference '{m.Value}' does not match the ticket's order #{order.Id}.");
            }
        });

        // Without "#", only the ticket's own order id counts as verified; any other id is left for the
        // leftover-number check below, so it still escalates.
        masked = ClaimPatterns.BareOrderId.Replace(masked, m =>
            string.Equals(m.Groups["id"].Value, order.Id, StringComparison.OrdinalIgnoreCase) ? " " : m.Value);

        masked = Consume(masked, ClaimPatterns.IsoDate, m =>
            CheckDate(DateOnly.TryParseExact(m.Value, "yyyy-MM-dd", out var d) ? d : null, m.Value, order, issues));

        foreach (var datePattern in rules.Dates)
        {
            masked = Consume(masked, datePattern, m =>
                CheckDate(ClaimPatterns.ToDate(m, rules, order), m.Value, order, issues));
        }

        masked = Consume(masked, rules.Money, m =>
        {
            var amount = ClaimPatterns.ParseAmount(m.Groups["amount"].Value, language);
            if (amount != order.Total)
            {
                issues.Add($"Amount '{m.Value.Trim()}' has no source in the order record (total is {order.Total:0.00} {order.Currency}).");
            }
        });

        masked = Consume(masked, rules.RelativeTime, m =>
            issues.Add($"Time commitment '{m.Value.Trim()}' cannot be verified against the record."));

        foreach (var (pattern, status) in rules.Statuses)
        {
            var current = masked;
            masked = Consume(masked, pattern, m =>
            {
                var negated = rules.NegationBefore.IsMatch(current[..m.Index]);
                if (!StatusClaimHolds(status, negated, order.Status))
                {
                    issues.Add($"Status claim '{(negated ? "not " : "")}{m.Value.Trim()}' contradicts the record (order is {order.Status}).");
                }
            });
        }

        // Anything numeric left over is a claim we could not parse: escalate rather than guess.
        foreach (Match m in ClaimPatterns.LeftoverNumber.Matches(masked))
        {
            issues.Add($"Unverifiable number '{m.Value}'.");
        }

        return FactCheckResult.Create(issues);
    }

    // Shipped → Delivered is a progression: "it shipped on the 3rd and was delivered on the 7th"
    // is true for a delivered order. "Not yet shipped" is only true before shipping.
    private static int Progress(OrderStatus s) => s switch
    {
        OrderStatus.Processing => 0,
        OrderStatus.Shipped => 1,
        OrderStatus.Delivered => 2,
        _ => -1,
    };

    internal static bool StatusClaimHolds(OrderStatus claimed, bool negated, OrderStatus actual)
    {
        if (claimed == OrderStatus.Cancelled || actual == OrderStatus.Cancelled)
        {
            return negated ? actual != claimed : actual == claimed;
        }

        if (claimed == OrderStatus.Processing)
        {
            return negated ? actual != OrderStatus.Processing : actual == OrderStatus.Processing;
        }

        return negated ? Progress(actual) < Progress(claimed) : Progress(actual) >= Progress(claimed);
    }

    private static void CheckDate(DateOnly? date, string raw, Order order, List<string> issues)
    {
        if (date is null)
        {
            issues.Add($"'{raw.Trim()}' is not a valid date.");
        }
        else if (date != order.ShippedOn && date != order.EstimatedDelivery)
        {
            issues.Add($"Date '{raw.Trim()}' does not match any date in the order record.");
        }
    }

    private static string Consume(string text, Regex regex, Action<Match> onMatch)
    {
        foreach (Match m in regex.Matches(text))
        {
            onMatch(m);
        }

        return regex.Replace(text, " ");
    }
}
