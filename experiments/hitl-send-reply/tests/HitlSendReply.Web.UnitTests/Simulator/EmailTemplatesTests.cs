using HitlSendReply.Web.Client.Simulator;
using Xunit;

namespace HitlSendReply.Web.UnitTests.Simulator;

/// <summary>The emails ready to send when writing as a customer.</summary>
public class EmailTemplatesTests
{
    public static TheoryData<string> Keys => [.. EmailTemplates.All.Select(t => t.Key)];

    [Fact]
    public void There_is_one_per_kind_of_case() =>
        Assert.Equal(["where", "damaged", "cancel", "address"], EmailTemplates.All.Select(t => t.Key));

    [Theory]
    [MemberData(nameof(Keys))]
    public void Each_is_written_in_the_customers_language_and_names_their_order(string key)
    {
        var template = EmailTemplates.All.Single(t => t.Key == key);

        var english = template.Write("en", "Ana Perez", "A-1042");
        var spanish = template.Write("es", "Mateo Rojas", "A-1090");

        Assert.Contains("my order #A-1042", english.Body);
        Assert.EndsWith("Ana", english.Body);
        Assert.Contains("mi pedido #A-1090", spanish.Body);
        Assert.EndsWith("Mateo", spanish.Body);
        Assert.NotEqual(english.Subject, spanish.Subject);
        Assert.DoesNotContain("{", english.Body + spanish.Body);
        Assert.DoesNotContain("\n", english.Subject + spanish.Subject);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Without_an_order_it_speaks_of_the_order_without_a_number(string key)
    {
        var template = EmailTemplates.All.Single(t => t.Key == key);

        Assert.DoesNotContain("#", template.Write("en", "Ana Perez", null).Body);
        Assert.Contains("mi pedido", template.Write("es", "Mateo Rojas", null).Body);
    }

    [Fact]
    public void The_button_is_named_in_the_language_of_the_screen() =>
        Assert.Equal(("It arrived damaged", "Llegó dañado"),
            (EmailTemplates.All[1].Label("en"), EmailTemplates.All[1].Label("es")));
}
