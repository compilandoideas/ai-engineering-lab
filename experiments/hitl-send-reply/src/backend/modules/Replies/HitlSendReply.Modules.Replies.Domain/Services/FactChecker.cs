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
/// A customer may have several orders. A sentence (or a line) that names one or more of them is
/// checked against those only; a reply that names none is checked against all of them.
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
        var rules = ClaimPatterns.For(language);

        // Each sentence is checked against the orders it names itself, so "#A-1 was delivered; #A-2 is
        // being prepared" is not verified by reading the first claim against the second order. A
        // sentence that names none falls back to the orders the whole reply names, then to all.
        // The reply is read twice and every issue of either reading counts. First with line breaks
        // as spaces: a break in the middle of a claim must not hide it.
        var whole = ClaimPatterns.Normalize(text);
        var namedAnywhere = Named(whole, orders);
        foreach (var sentence in ClaimPatterns.Sentence.Split(whole))
        {
            CheckSentence(sentence, orders, namedAnywhere, rules, language, issues);
        }

        // Then with a line break as the end of a sentence too: in a list with no punctuation
        // ("Order #A-1: delivered\nOrder #A-2: being prepared") each line is about its own order.
        if (ClaimPatterns.LineBreak.IsMatch(text))
        {
            foreach (var line in ClaimPatterns.LineBreak.Split(text))
            {
                foreach (var sentence in ClaimPatterns.Sentence.Split(ClaimPatterns.Normalize(line)))
                {
                    CheckSentence(sentence, orders, namedAnywhere, rules, language, issues);
                }
            }
        }

        return FactCheckResult.Create([.. issues.Distinct(StringComparer.Ordinal)]);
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
        var names = orders.SelectMany(o => o.Lines).Select(l => l.Name).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => n.Length).ToList();

        // Product names are taken out of the text below. What they would hide is looked for first.
        CheckClaimsThroughProductNames(masked, names, rules, issues);

        foreach (var name in names)
        {
            // A name with no letter ("2024", "10") cannot be told from a number the reply states, and a
            // name that reads as a claim ("Delivered today") is not taken as a verified product.
            Action<Match> onMatch = !name.Any(char.IsLetter)
                ? _ => issues.Add($"Product name '{name}' has no letters and cannot be told from a number.")
                : ClaimPatterns.ReadsAsClaim(name)
                    ? _ => issues.Add($"Product name '{name}' reads as a claim and cannot be verified.")
                    : m => CheckProduct(m, name, scope, issues);
            masked = Consume(masked, ClaimPatterns.Product(name), onMatch);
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

    // A claim written with the words of a product name ("by Friday" when a product is called
    // "Friday") disappears when the name is taken out as a verified product, and a name between a
    // negation and a status ("not Express delivered") turns the claim around. Both escalate. A claim
    // wholly outside the names is left to the checks that run after the names are taken out.
    private static void CheckClaimsThroughProductNames(string text, IReadOnlyList<string> names, ClaimPatterns rules, List<string> issues)
    {
        var spans = names
            .SelectMany(name => ClaimPatterns.Product(name).Matches(text))
            .Select(m => m.Groups["name"])
            .Select(g => (Start: g.Index, End: g.Index + g.Length))
            .ToList();
        if (spans.Count == 0)
        {
            return;
        }

        bool TouchesName(Match m) => spans.Any(s => m.Index < s.End && s.Start < m.Index + m.Length);

        foreach (var pattern in (Regex[])[rules.RelativeTime, rules.Handoff, .. rules.Statuses.Select(s => s.Pattern)])
        {
            foreach (Match m in pattern.Matches(text))
            {
                if (TouchesName(m))
                {
                    issues.Add($"Claim '{m.Value.Trim()}' is written with the words of a product name and cannot be verified.");
                }
            }
        }

        // The same text with the names blanked, each character in its place.
        var blank = text.ToCharArray();
        foreach (var (start, end) in spans)
        {
            Array.Fill(blank, ' ', start, end - start);
        }

        var withoutNames = new string(blank);
        foreach (var (pattern, _) in rules.Statuses)
        {
            foreach (Match m in pattern.Matches(withoutNames))
            {
                if (!TouchesName(m) && rules.NegationBefore.IsMatch(withoutNames[..m.Index]) != rules.NegationBefore.IsMatch(text[..m.Index]))
                {
                    issues.Add($"Status claim '{m.Value.Trim()}' reads as negated only without the product name before it.");
                }
            }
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
