using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Services;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Orders;

namespace HitlSendReply.Modules.Orders.Application.Orders.GetOrder;

internal sealed class GetOrderQueryHandler(ICustomerRepository customers, IOrderRepository orders)
    : IQueryHandler<GetOrderQuery, OrderDto>
{
    public async Task<Result<OrderDto>> Handle(GetOrderQuery query, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(query.OrderId, cancellationToken) is not { } order
            || await customers.FindAsync(order.CustomerId, cancellationToken) is not { } customer)
        {
            return Result.Failure<OrderDto>(OrderErrors.NotFound(query.OrderId));
        }

        return order.ToDto(customer);
    }
}
