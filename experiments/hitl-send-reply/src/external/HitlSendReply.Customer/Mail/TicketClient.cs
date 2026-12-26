using System.Net;
using System.Net.Http.Json;

namespace HitlSendReply.Customer.Mail;

/// <summary>
/// What support holds for the address the customer writes from: their ticket and their orders, read
/// from the Agent API. One address per call; the client never sees anyone else's.
/// </summary>
public sealed class TicketClient(HttpClient http)
{
    /// <returns>Null when support has no ticket for that address, or the API did not answer.</returns>
    public async Task<CustomerTicket?> FindAsync(string address, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(address))
            return null;

        try
        {
            using var response = await http.GetAsync($"api/tickets/by-address?address={Uri.EscapeDataString(address.Trim())}", cancellationToken);
            return response.StatusCode == HttpStatusCode.OK
                ? await response.Content.ReadFromJsonAsync<CustomerTicket>(cancellationToken)
                : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }
}

/// <summary>The customer's ticket and every order support has for them, most recent first.</summary>
public sealed record CustomerTicket(
    string Id,
    string CustomerAddress,
    string? CustomerName,
    bool IsClosed,
    string Language,
    IReadOnlyList<CustomerOrder> Orders);

/// <summary>One order with its products. Amounts are in Currency.</summary>
public sealed record CustomerOrder(
    string Id,
    string Status,
    DateOnly? ShippedOn,
    DateOnly? EstimatedDelivery,
    decimal Total,
    string Currency,
    IReadOnlyList<CustomerOrderLine> Lines);

public sealed record CustomerOrderLine(
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal);
