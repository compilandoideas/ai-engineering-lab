using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Services;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;

namespace HitlSendReply.Modules.Orders.Application.Orders.ListOrders;

internal sealed class ListOrdersQueryHandler(ICustomerRepository customers, IOrderRepository orders)
    : IQueryHandler<ListOrdersQuery, IReadOnlyList<OrderDto>>
{
    public async Task<Result<IReadOnlyList<OrderDto>>> Handle(ListOrdersQuery query, CancellationToken cancellationToken)
    {
        if (query.CustomerId is { } customerId && await customers.FindAsync(customerId, cancellationToken) is null)
        {
            return Result.Failure<IReadOnlyList<OrderDto>>(CustomerErrors.NotFound(customerId));
        }

        var owners = (await customers.ListAsync(cancellationToken)).ToDictionary(c => c.Id);
        IReadOnlyList<OrderDto> found =
        [
            .. (await orders.ListAsync(query.CustomerId, cancellationToken))
                .Where(order => owners.ContainsKey(order.CustomerId))
                .Select(order => order.ToDto(owners[order.CustomerId])),
        ];

        return Result.Success(found);
    }
}
