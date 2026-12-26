using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;

namespace HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;

/// <summary>Creates a customer. Their address is unique; the language is "en" or "es", English when missing.</summary>
public sealed record CreateCustomerCommand(
    string Name,
    string Address,
    string? Language)
    : ICommand<CustomerDto>;
