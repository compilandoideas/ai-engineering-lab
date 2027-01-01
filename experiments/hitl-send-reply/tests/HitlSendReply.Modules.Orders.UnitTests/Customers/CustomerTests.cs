using HitlSendReply.Modules.Orders.Domain.Customers;
using Xunit;

namespace HitlSendReply.Modules.Orders.UnitTests.Customers;

/// <summary>The customer aggregate on its own.</summary>
public class CustomerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_new_customer_raises_CustomerCreated_with_a_normalized_address()
    {
        var customer = Customer.Create(CustomerId.New(), " Camila Reyes ", " Camila.Reyes@Example.com ", "ES", Now).Value;

        var created = Assert.IsType<CustomerCreatedDomainEvent>(Assert.Single(customer.DomainEvents));
        Assert.Equal(("Camila Reyes", "camila.reyes@example.com", "es"), (customer.Name, customer.Address, customer.Language));
        Assert.Equal((customer.Id, "Camila Reyes", "camila.reyes@example.com", "es"),
            (created.CustomerId, created.Name, created.Address, created.Language));
    }

    [Fact]
    public void Without_a_language_the_customer_is_answered_in_english() =>
        Assert.Equal("en", Customer.Create(CustomerId.New(), "Sam Lee", "sam.lee@example.com", null, Now).Value.Language);

    [Theory]
    [InlineData("", "a@example.com", "en", "Customers.NameRequired")]
    [InlineData("Sam", " ", "en", "Customers.AddressRequired")]
    [InlineData("Sam", "a@example.com", "fr", "Customers.UnknownLanguage")]
    public void A_customer_needs_a_name_an_address_and_a_known_language(string name, string address, string language, string error) =>
        Assert.Equal(error, Customer.Create(CustomerId.New(), name, address, language, Now).Error.Code);
}
