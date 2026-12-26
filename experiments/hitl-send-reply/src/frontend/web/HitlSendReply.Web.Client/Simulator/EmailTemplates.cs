namespace HitlSendReply.Web.Client.Simulator;

/// <summary>
/// Emails a customer would write, ready to send: one per kind of case the policy treats differently.
/// A question about the order is answered from the record; a complaint, a cancellation or a change
/// needs a person. Each is written in the customer's language and names their order when they have one.
/// </summary>
public sealed record EmailTemplate(
    string Key,
    string LabelEn,
    string LabelEs,
    string SubjectEn,
    string SubjectEs,
    string BodyEn,
    string BodyEs)
{
    /// <summary>The name on the button, in the language of the screen.</summary>
    public string Label(string screenLanguage) => screenLanguage == "es" ? LabelEs : LabelEn;

    /// <summary>The email in the customer's language. Without an order it speaks of "my order".</summary>
    public (string Subject, string Body) Write(string customerLanguage, string customerName, string? orderNumber)
    {
        var spanish = customerLanguage == "es";
        var order = orderNumber is null
            ? (spanish ? "mi pedido" : "my order")
            : (spanish ? $"mi pedido #{orderNumber}" : $"my order #{orderNumber}");
        var first = customerName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? customerName;
        var body = (spanish ? BodyEs : BodyEn).Replace("{order}", order).Replace("{name}", first);
        return (spanish ? SubjectEs : SubjectEn, body);
    }
}

public static class EmailTemplates
{
    public static readonly IReadOnlyList<EmailTemplate> All =
    [
        new(
            Key: "where",
            LabelEn: "Where is my order?",
            LabelEs: "¿Dónde está mi pedido?",
            SubjectEn: "Where is my order?",
            SubjectEs: "¿Dónde está mi pedido?",
            BodyEn: "Hi,\n\nCould you tell me where {order} is?\n\nThanks,\n{name}",
            BodyEs: "Hola,\n\n¿Me pueden decir dónde está {order}?\n\nGracias,\n{name}"),
        new(
            Key: "damaged",
            LabelEn: "It arrived damaged",
            LabelEs: "Llegó dañado",
            SubjectEn: "My order arrived damaged",
            SubjectEs: "Mi pedido llegó dañado",
            BodyEn: "Hi,\n\nWhat I got in {order} arrived damaged. I want my money back.\n\n{name}",
            BodyEs: "Hola,\n\nLo que recibí en {order} llegó dañado. Quiero que me devuelvan el dinero.\n\n{name}"),
        new(
            Key: "cancel",
            LabelEn: "I want to cancel",
            LabelEs: "Quiero cancelar",
            SubjectEn: "Please cancel my order",
            SubjectEs: "Quiero cancelar mi pedido",
            BodyEn: "Hi,\n\nI no longer need it. Please cancel {order}.\n\n{name}",
            BodyEs: "Hola,\n\nYa no lo necesito. Por favor cancelen {order}.\n\n{name}"),
        new(
            Key: "address",
            LabelEn: "Change of address",
            LabelEs: "Cambio de dirección",
            SubjectEn: "Change of delivery address",
            SubjectEs: "Cambio de dirección de entrega",
            BodyEn: "Hi,\n\nI moved last week. Could you send {order} to my new address?\n\nThanks,\n{name}",
            BodyEs: "Hola,\n\nMe cambié de casa la semana pasada. ¿Pueden enviar {order} a mi dirección nueva?\n\nGracias,\n{name}"),
    ];
}
