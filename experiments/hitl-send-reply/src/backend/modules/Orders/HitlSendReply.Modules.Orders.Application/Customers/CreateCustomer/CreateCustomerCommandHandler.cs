using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Services;
using HitlSendReply.Modules.Orders.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Orders.Domain.Customers;

namespace HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;

internal sealed class CreateCustomerCommandHandler(ICustomerRepository customers, TimeProvider time)
    : ICommandHandler<CreateCustomerCommand, CustomerDto>
{
    public async Task<Result<CustomerDto>> Handle(CreateCustomerCommand command, CancellationToken cancellationToken)
    {
        var address = command.Address.Trim().ToLowerInvariant();
        if (await customers.FindByAddressAsync(address, cancellationToken) is not null)
        {
            return Result.Failure<CustomerDto>(CustomerErrors.AddressTaken(address));
        }

        var created = Customer.Create(Guid.CreateVersion7(), command.Name, address, command.Language, time.GetUtcNow());
        if (created.IsFailure)
        {
            return Result.Failure<CustomerDto>(created.Error);
        }

        await customers.AddAsync(created.Value, cancellationToken);

        return created.Value.ToDto();
    }
}
