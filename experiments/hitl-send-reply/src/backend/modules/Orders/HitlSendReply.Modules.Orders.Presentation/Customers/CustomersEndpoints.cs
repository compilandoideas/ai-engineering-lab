using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;
using HitlSendReply.Modules.Orders.Application.Customers.ListCustomers;
using HitlSendReply.Modules.Orders.Application.Orders.ListOrders;
using HitlSendReply.Modules.Orders.Domain.Customers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Orders.Presentation.Customers;

/// <summary>The customers' HTTP API: one route per use case.</summary>
internal sealed class CustomersEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var customers = app.MapGroup("api/customers").WithTags(Tags.Customers);

        customers.MapPost("", CreateCustomer)
            .WithName(nameof(CreateCustomer))
            .Produces<CustomerDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        customers.MapGet("", ListCustomers)
            .WithName(nameof(ListCustomers))
            .Produces<IReadOnlyList<CustomerDto>>();

        customers.MapGet("{customerId:guid}/orders", ListCustomerOrders)
            .WithName(nameof(ListCustomerOrders))
            .Produces<IReadOnlyList<OrderDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CreateCustomer(
        CreateCustomerRequest request,
        ICommandHandler<CreateCustomerCommand, CustomerDto> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateCustomerCommand(request.Name, request.Address, request.Language);

        Result<CustomerDto> result = await handler.Handle(command, cancellationToken);

        return result.Match(customer => Results.Created($"/api/customers/{customer.Id}/orders", customer), ApiResults.Problem);
    }

    private static async Task<IResult> ListCustomers(
        IQueryHandler<ListCustomersQuery, IReadOnlyList<CustomerDto>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<CustomerDto>> result = await handler.Handle(new ListCustomersQuery(), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }

    private static async Task<IResult> ListCustomerOrders(
        Guid customerId,
        IQueryHandler<ListOrdersQuery, IReadOnlyList<OrderDto>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<OrderDto>> result = await handler.Handle(new ListOrdersQuery(new CustomerId(customerId)), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }
}
