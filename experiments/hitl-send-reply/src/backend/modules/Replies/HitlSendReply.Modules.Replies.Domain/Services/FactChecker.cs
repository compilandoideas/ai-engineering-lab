using System.Globalization;
using System.Text.RegularExpressions;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Publishing;

namespace HitlSendReply.Modules.Replies.Domain.Services;

/// <summary>
/// Extracts the claims a reply makes about the customer's orders (order id, dates, amounts, products
/// and their quantities, status, time commitments) and compares them with the system of record. It
/// does not trust the model to declare its claims. Anything it cannot extract or verify is an issue,
/// which sends the draft to a human.
/// </summary>
/// <remarks>
/// A customer may have several orders. A reply that names one or more of them is checked against
/// those only; a reply that names none is checked against all of them.
/// Deliberately narrow: it checks that a stated value exists in the record, not that it is attached
/// to the right field ("shipped on" vs "arrives on") or, without an order id, to the right order.
/// That gap is documented as a limitation.
/// </remarks>
public static class FactChecker
{
    /// <summary>A reply about a customer with one order.</summary>
    public static FactCheckResult Check(string text, Order order, Language language = Language.En) =>
        Check(text, [order], language);

    public static FactCheckResult Check(string text, IReadOnlyList<Order> orders, Language language = Language.En)
    {
        var issues = new List<string>();

        // Each sentence is checked against the orders it names itself, so "#A-1 was delivered; #A-2 is
        // being prepared" is not verified by reading the first claim against the second order. A
        // sentence that names none falls back to the orders the whole reply names, then to all.
        // Line breaks become spaces first: a break in the middle of a claim must not hide it.
        text = ClaimPatterns.Whitespace.Replace(text, " ");
        var namedAnywhere = Named(text, orders);
        foreach (var sentence in ClaimPatterns.Sentence.Split(text))
        {
            CheckSentence(sentence, orders, namedAnywhere, ClaimPatterns.For(language), language, issues);
        }

        return FactCheckResult.Create(issues);
    }

    private static List<Order> Named(string text, IReadOnlyList<Order> orders) =>
    [
        .. orders.Where(o =>
            ClaimPatterns.OrderRef.Matches(text).Concat(ClaimPatterns.BareOrderId.Matches(text))
                .Any(m => string.Equals(m.Groups["id"].Value, o.Id, StringComparison.OrdinalIgnoreCase))),
    ];

    private static void CheckSentence(
        string text, IReadOnlyList<Order> orders, IReadOnlyList<Order> namedAnywhere, ClaimPatterns rules, Language language, List<string> issues)
    {
        var masked = text;
        var named = new List<Order>();

        Order? Find(string id) => orders.FirstOrDefault(o => string.Equals(o.Id, id, StringComparison.OrdinalIgnoreCase));

        void Name(Order order)
        {
            if (!named.Contains(order))
            {
                named.Add(order);
            }
        }

        masked = Consume(masked, ClaimPatterns.OrderRef, m =>
        {
            if (Find(m.Groups["id"].Value) is { } order)
            {
                Name(order);
            }
            else
            {
                issues.Add(orders.Count == 1
                    ? $"Order reference '{m.Value}' does not match the ticket's order #{orders[0].Id}."
                    : $"Order reference '{m.Value}' is not one of the customer's orders ({Ids(orders)}).");
            }
        });

        // Without "#", only an order id of this customer counts as verified; any other id is left for
        // the leftover-number check below, so it still escalates.
        masked = ClaimPatterns.BareOrderId.Replace(masked, m =>
        {
            if (Find(m.Groups["id"].Value) is not { } order)
            {
                return m.Value;
            }

            Name(order);
            return " ";
        });

        // The orders this sentence talks about: the ones it names, else the ones the reply names, else all.
        IReadOnlyList<Order> scope = named.Count > 0 ? named : namedAnywhere.Count > 0 ? namedAnywhere : orders;
        var years = Years(scope);

        masked = Consume(masked, ClaimPatterns.IsoDate, m =>
            CheckDate(DateOnly.TryParseExact(m.Value, "yyyy-MM-dd", out var d) ? [d] : [], m.Value, scope, issues));

        foreach (var datePattern in rules.Dates)
        {
            // A date written without its year is tried with each year the record has a date in.
            masked = Consume(masked, datePattern, m =>
                CheckDate([.. years.Select(year => ClaimPatterns.ToDate(m, rules, year)).OfType<DateOnly>().Distinct()], m.Value, scope, issues));
        }

        masked = Consume(masked, rules.Money, m =>
        {
            var amount = ClaimPatterns.ParseAmount(m.Groups["amount"].Value, language);
            if (!Amounts(scope).Contains(amount))
            {
                issues.Add(scope.Count == 1
                    ? $"Amount '{m.Value.Trim()}' has no source in the order record (total is {scope[0].Total.ToString("0.00", CultureInfo.InvariantCulture)} {scope[0].Currency})."
                    : $"Amount '{m.Value.Trim()}' has no source in the order record.");
            }
        });

        // Longest names first, so "Laptop sleeve" is not read as "Laptop".
        foreach (var name in orders.SelectMany(o => o.Lines).Select(l => l.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => n.Length))
        {
            // A name that reads as a claim ("Delivered today") is not taken as a verified product.
            masked = ClaimPatterns.ReadsAsClaim(name)
                ? Consume(masked, ClaimPatterns.Product(name), _ => issues.Add($"Product name '{name}' reads as a claim and cannot be verified."))
                : Consume(masked, ClaimPatterns.Product(name), m => CheckProduct(m, name, scope, issues));
        }

        masked = Consume(masked, rules.RelativeTime, m =>
            issues.Add($"Time commitment '{m.Value.Trim()}' cannot be verified against the record."));

        foreach (var (pattern, status) in rules.Statuses)
        {
            var current = masked;
            masked = Consume(masked, pattern, m =>
            {
                var negated = rules.NegationBefore.IsMatch(current[..m.Index]);
                if (!scope.Any(order => StatusClaimHolds(status, negated, order.Status)))
                {
                    issues.Add($"Status claim '{(negated ? "not " : "")}{m.Value.Trim()}' contradicts the record ({Statuses(scope)}).");
                }
            });
        }

        // Anything numeric left over is a claim we could not parse: escalate rather than guess.
        foreach (Match m in ClaimPatterns.LeftoverNumber.Matches(masked))
        {
            issues.Add($"Unverifiable number '{m.Value}'.");
        }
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

    private static void CheckDate(IReadOnlyList<DateOnly> candidates, string raw, IReadOnlyList<Order> scope, List<string> issues)
    {
        if (candidates.Count == 0)
        {
            issues.Add($"'{raw.Trim()}' is not a valid date.");
        }
        else if (!candidates.Any(date => scope.Any(order => date == order.ShippedOn || date == order.EstimatedDelivery)))
        {
            issues.Add($"Date '{raw.Trim()}' does not match any date in the order record.");
        }
    }

    // A product is verified when the orders in scope have it and, if a quantity is written, with that quantity.
    private static void CheckProduct(Match m, string name, IReadOnlyList<Order> scope, List<string> issues)
    {
        var lines = scope.SelectMany(o => o.Lines).Where(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (lines.Count == 0)
        {
            issues.Add($"Product '{name}' is not in {(scope.Count == 1 ? $"order #{scope[0].Id}" : "the orders the reply names")}.");
            return;
        }

        if (!m.Groups["qty"].Success)
        {
            return;
        }

        // A quantity that cannot be read (too long, digits of another script) is not a match: it escalates.
        var raw = m.Groups["qty"].Value;
        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity) || lines.All(l => l.Quantity != quantity))
        {
            issues.Add($"Quantity {raw} of '{name}' does not match the order record ({string.Join(", ", lines.Select(l => l.Quantity).Distinct())}).");
        }
    }

    // What a reply may quote as money: an order's total, a product's price and what a line adds up to.
    private static HashSet<decimal> Amounts(IReadOnlyList<Order> scope) =>
    [
        .. scope.Select(o => o.Total),
        .. scope.SelectMany(o => o.Lines).SelectMany(l => new[] { l.UnitPrice, l.Subtotal }),
    ];

    private static IReadOnlyList<int> Years(IReadOnlyList<Order> scope)
    {
        var years = scope
            .SelectMany(o => new[] { o.ShippedOn, o.EstimatedDelivery })
            .OfType<DateOnly>()
            .Select(d => d.Year)
            .Distinct()
            .ToList();
        return years.Count > 0 ? years : [DateTime.UtcNow.Year];
    }

    private static string Ids(IReadOnlyList<Order> orders) =>
        orders.Count == 0 ? "there are none" : string.Join(", ", orders.Select(o => $"#{o.Id}"));

    private static string Statuses(IReadOnlyList<Order> scope) => scope.Count switch
    {
        0 => "the customer has no orders",
        1 => $"order is {scope[0].Status}",
        _ => $"orders are {string.Join(", ", scope.Select(o => $"#{o.Id} {o.Status}"))}",
    };

    private static string Consume(string text, Regex regex, Action<Match> onMatch)
    {
        foreach (Match m in regex.Matches(text))
        {
            onMatch(m);
        }

        return regex.Replace(text, " ");
    }
}
