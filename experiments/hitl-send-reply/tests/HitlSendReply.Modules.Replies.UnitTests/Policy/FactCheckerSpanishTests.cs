using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using Xunit;


namespace HitlSendReply.Modules.Replies.UnitTests.Policy;

public class FactCheckerSpanishTests
{
    private static readonly Order Shipped = SampleTickets.Get("T-1001", Language.Es).Orders[0];     // #A-1042, 12/11 y 21/11, 129,90
    private static readonly Order Processing = SampleTickets.Get("T-1003", Language.Es).Orders[0];  // #A-1103, ETA 28/11, 1.500,00
    private static readonly Order Delivered = SampleTickets.Get("T-1002", Language.Es).Orders[0];   // #A-1077, 3/11 y 7/11, 89,90

    [Theory]
    [InlineData("Según nuestro sistema, su pedido #A-1042 se despachó el 12 de noviembre.")]
    [InlineData("El pedido #A-1042 fue despachado el 12 de noviembre de 2026 y llegará el 21 de noviembre.")]
    [InlineData("Se despachó el 12/11.")]
    [InlineData("El total de su pedido fue de $129,90.")]
    [InlineData("El total de su pedido fue de 129,90 USD.")]
    [InlineData("Gracias por su mensaje, quedó registrado en su ticket.")]
    [InlineData("Su pedido A-1042 se despachó el 12 de noviembre.")]
    [InlineData("El pedido número A-1042 fue despachado el 12 de noviembre.")]
    public void Verifica_cuando_cada_dato_coincide(string text) =>
        Assert.True(FactChecker.Check(text, Shipped, Language.Es).Verified);

    [Theory]
    [InlineData("El total de su pedido es de $1.500.")]
    [InlineData("El total de su pedido es de $1.500,00.")]
    [InlineData("Su pedido #A-1103 está en preparación; llegará el 28 de noviembre.")]
    public void Entiende_separador_de_miles_y_estados_en_espanol(string text) =>
        Assert.True(FactChecker.Check(text, Processing, Language.Es).Verified);

    [Theory]
    [InlineData("Su pedido #A-1042 se despachó el 14 de noviembre.", "does not match any date")]
    [InlineData("Su pedido #A-9999 se despachó el 12 de noviembre.", "does not match the ticket's order")]
    [InlineData("Su pedido A-9999 se despachó el 12 de noviembre.", "Unverifiable number")]
    [InlineData("Le reembolsaremos $500.", "has no source")]
    [InlineData("Le reembolsaremos $1.500.", "has no source")] // 1500 ≠ 129,90
    [InlineData("Su pedido llegará mañana.", "cannot be verified")]
    [InlineData("Le responderemos hoy.", "cannot be verified")]
    [InlineData("Llegará dentro de tres días hábiles.", "cannot be verified")]
    [InlineData("Llegará en dos días.", "cannot be verified")]
    [InlineData("Llegará en 3 días.", "Unverifiable number")]
    [InlineData("Su pedido fue entregado.", "contradicts the record")]
    [InlineData("Se despachó el 31 de febrero.", "not a valid date")]
    public void Escala_lo_que_no_puede_verificar(string text, string expectedIssue)
    {
        var result = FactChecker.Check(text, Shipped, Language.Es);

        Assert.False(result.Verified);
        Assert.Contains(result.Issues, i => i.Contains(expectedIssue, StringComparison.Ordinal));
    }

    [Fact]
    public void El_numero_de_pedido_sin_almohadilla_se_verifica_como_con_ella()
    {
        // Borrador real de gpt-4.1-mini (T-1002, 2026-12-15): sin "#" el 1077 quedaba como número suelto y escalaba.
        const string draft = "Hola, su pedido con número A-1077 ya fue entregado. Fue enviado el 3 de noviembre de 2026 y la entrega estimada fue el 7 de noviembre de 2026. Gracias por su mensaje.";

        var result = FactChecker.Check(draft, Delivered, Language.Es);

        Assert.True(result.Verified, string.Join(" | ", result.Issues));
    }

    [Fact]
    public void El_monto_en_ingles_no_se_lee_con_reglas_espanolas()
    {
        // "$1,500" in a Spanish ticket means 1.5: it does not match 1500 and escalates. Conservative by design.
        Assert.False(FactChecker.Check("El total es de $1,500.", Processing, Language.Es).Verified);
    }
}
