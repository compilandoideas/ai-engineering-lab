using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Services;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;

namespace HitlSendReply.Modules.Orders.Application.Customers.ListCustomers;

internal sealed class ListCustomersQueryHandler(ICustomerRepository customers)
    : IQueryHandler<ListCustomersQuery, IReadOnlyList<CustomerDto>>
{
    public async Task<Result<IReadOnlyList<CustomerDto>>> Handle(ListCustomersQuery query, CancellationToken cancellationToken)
    {
        IReadOnlyList<CustomerDto> all = [.. (await customers.ListAsync(cancellationToken)).Select(c => c.ToDto())];
        return Result.Success(all);
    }
}
