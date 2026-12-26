using System.Net.Http.Json;
using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Web.Client.Api;

/// <summary>
/// Customers and orders over the HTTP contract under /api. A refusal comes back as the problem
/// detail the API wrote, so a dialog can show it as is.
/// </summary>
public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<CustomerDto>> ListCustomersAsync(CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<List<CustomerDto>>("api/customers", cancellationToken) ?? [];

    public async Task<IReadOnlyList<OrderDto>> ListOrdersAsync(Guid? customerId = null, CancellationToken cancellationToken = default) =>
        await http.GetFromJsonAsync<List<OrderDto>>(
            customerId is { } id ? $"api/customers/{id}/orders" : "api/orders", cancellationToken) ?? [];

    public async Task<ApiResult<CustomerDto>> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default) =>
        await ReadAsync<CustomerDto>(await http.PostAsJsonAsync("api/customers", request, cancellationToken), cancellationToken);

    public async Task<ApiResult<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default) =>
        await ReadAsync<OrderDto>(await http.PostAsJsonAsync("api/orders", request, cancellationToken), cancellationToken);

    public async Task<ApiResult<OrderDto>> ChangeStatusAsync(Guid orderId, ChangeOrderStatusRequest request, CancellationToken cancellationToken = default) =>
        await ReadAsync<OrderDto>(await http.PutAsJsonAsync($"api/orders/{orderId}/status", request, cancellationToken), cancellationToken);

    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return new ApiResult<T>(await response.Content.ReadFromJsonAsync<T>(cancellationToken), null);

        Problem? problem = null;

        try
        {
            problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
        }
        catch (System.Text.Json.JsonException)
        {
            // Not a problem detail: the status says what there is to say.
        }

        // A validation failure lists what is wrong field by field; that is what the person needs to read.
        var details = problem?.Errors?.Select(e => e.Description).Where(d => !string.IsNullOrWhiteSpace(d)).ToList();
        var message = details is { Count: > 0 }
            ? string.Join(" ", details)
            : problem?.Detail ?? problem?.Title ?? $"HTTP {(int)response.StatusCode}";
        return new ApiResult<T>(default, message, (int)response.StatusCode);
    }

    private sealed record Problem(
        string? Title,
        string? Detail,
        IReadOnlyList<ProblemError>? Errors);

    private sealed record ProblemError(
        string? Code,
        string? Description);
}
