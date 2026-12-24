using System.Globalization;
using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Services;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.CreateOrder;

internal sealed class CreateOrderCommandHandler(ICustomerRepository customers, IOrderRepository orders, TimeProvider time)
    : ICommandHandler<CreateOrderCommand, OrderDto>
{
    private const string NumberPrefix = "A-";
    private const int FirstNumber = 2001;

    public async Task<Result<OrderDto>> Handle(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        if (await customers.FindAsync(command.CustomerId, cancellationToken) is not { } customer)
        {
            return Result.Failure<OrderDto>(CustomerErrors.NotFound(command.CustomerId));
        }

        if (!Enum.TryParse<OrderStatus>(command.Status, ignoreCase: true, out var status) || !Enum.IsDefined(status))
        {
            return Result.Failure<OrderDto>(OrderErrors.UnknownStatus(command.Status));
        }

        var lines = new List<OrderLine>();
        foreach (var line in command.Lines)
        {
            var created = OrderLine.Create(line.Name, line.Quantity, line.UnitPrice);
            if (created.IsFailure)
            {
                return Result.Failure<OrderDto>(created.Error);
            }

            lines.Add(created.Value);
        }

        var taken = await orders.NumbersOfAsync(customer.Id, cancellationToken);
        var number = string.IsNullOrWhiteSpace(command.Number) ? NextNumber(taken) : command.Number.Trim().ToUpperInvariant();
        if (taken.Contains(number, StringComparer.OrdinalIgnoreCase))
        {
            return Result.Failure<OrderDto>(OrderErrors.NumberTaken(number));
        }

        var order = Order.Create(
            Guid.CreateVersion7(),
            customer.Id,
            number,
            status,
            command.ShippedOn,
            command.EstimatedDelivery,
            lines,
            time.GetUtcNow());
        if (order.IsFailure)
        {
            return Result.Failure<OrderDto>(order.Error);
        }

        await orders.AddAsync(order.Value, cancellationToken);

        return order.Value.ToDto(customer);
    }

    // One above the highest "A-<digits>" the customer has, starting at A-2001 (the samples end below it).
    private static string NextNumber(IReadOnlyList<string> taken)
    {
        var highest = taken
            .Where(n => n.StartsWith(NumberPrefix, StringComparison.OrdinalIgnoreCase))
            .Select(n => int.TryParse(n.AsSpan(NumberPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();

        return string.Create(CultureInfo.InvariantCulture, $"{NumberPrefix}{Math.Max(highest + 1, FirstNumber)}");
    }
}
