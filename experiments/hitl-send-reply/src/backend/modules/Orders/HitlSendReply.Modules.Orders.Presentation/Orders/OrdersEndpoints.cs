using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Common.Domain;
using HitlSendReply.Common.Presentation.Endpoints;
using HitlSendReply.Common.Presentation.Results;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Modules.Orders.Application.Orders.ChangeOrderStatus;
using HitlSendReply.Modules.Orders.Application.Orders.CreateOrder;
using HitlSendReply.Modules.Orders.Application.Orders.GetOrder;
using HitlSendReply.Modules.Orders.Application.Orders.ListOrders;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Orders.Domain.Orders;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace HitlSendReply.Modules.Orders.Presentation.Orders;

/// <summary>The orders' HTTP API: one route per use case.</summary>
internal sealed class OrdersEndpoints : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("api/orders").WithTags(Tags.Orders);

        orders.MapPost("", CreateOrder)
            .WithName(nameof(CreateOrder))
            .Produces<OrderDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        orders.MapGet("", ListOrders)
            .WithName(nameof(ListOrders))
            .Produces<IReadOnlyList<OrderDto>>();

        orders.MapGet("{orderId:guid}", GetOrder)
            .WithName(nameof(GetOrder))
            .Produces<OrderDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        orders.MapPut("{orderId:guid}/status", ChangeOrderStatus)
            .WithName(nameof(ChangeOrderStatus))
            .Produces<OrderDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> ChangeOrderStatus(
        Guid orderId,
        ChangeOrderStatusRequest request,
        ICommandHandler<ChangeOrderStatusCommand, OrderDto> handler,
        CancellationToken cancellationToken)
    {
        var command = new ChangeOrderStatusCommand(new OrderId(orderId), request.Status, request.ShippedOn, request.EstimatedDelivery);

        Result<OrderDto> result = await handler.Handle(command, cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }

    private static async Task<IResult> CreateOrder(
        CreateOrderRequest request,
        ICommandHandler<CreateOrderCommand, OrderDto> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateOrderCommand(
            new CustomerId(request.CustomerId),
            request.Number,
            request.Status,
            request.ShippedOn,
            request.EstimatedDelivery,
            [.. (request.Lines ?? []).Select(line => new CreateOrderLine(line.Name, line.Quantity, line.UnitPrice))]);

        Result<OrderDto> result = await handler.Handle(command, cancellationToken);

        return result.Match(order => Results.Created($"/api/orders/{order.Id}", order), ApiResults.Problem);
    }

    private static async Task<IResult> ListOrders(
        IQueryHandler<ListOrdersQuery, IReadOnlyList<OrderDto>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<OrderDto>> result = await handler.Handle(new ListOrdersQuery(), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }

    private static async Task<IResult> GetOrder(
        Guid orderId,
        IQueryHandler<GetOrderQuery, OrderDto> handler,
        CancellationToken cancellationToken)
    {
        Result<OrderDto> result = await handler.Handle(new GetOrderQuery(new OrderId(orderId)), cancellationToken);

        return result.Match(Results.Ok, ApiResults.Problem);
    }
}
