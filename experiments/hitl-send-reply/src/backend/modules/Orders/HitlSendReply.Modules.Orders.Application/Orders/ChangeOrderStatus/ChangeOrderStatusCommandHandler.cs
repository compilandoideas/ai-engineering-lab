using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Services;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.ChangeOrderStatus;

internal sealed class ChangeOrderStatusCommandHandler(ICustomerRepository customers, IOrderRepository orders)
    : ICommandHandler<ChangeOrderStatusCommand, OrderDto>
{
    public async Task<Result<OrderDto>> Handle(ChangeOrderStatusCommand command, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(command.OrderId, cancellationToken) is not { } order
            || await customers.FindAsync(order.CustomerId, cancellationToken) is not { } customer)
            return Result.Failure<OrderDto>(OrderErrors.NotFound(command.OrderId));

        if (!Enum.TryParse<OrderStatus>(command.Status, ignoreCase: true, out var status) || !Enum.IsDefined(status))
            return Result.Failure<OrderDto>(OrderErrors.UnknownStatus(command.Status));

        var changed = order.ChangeStatus(status, command.ShippedOn, command.EstimatedDelivery);

        if (changed.IsFailure)
            return Result.Failure<OrderDto>(changed.Error);

        await orders.SaveStatusAsync(order, cancellationToken);

        return order.ToDto(customer);
    }
}
