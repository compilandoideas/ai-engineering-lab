namespace HitlSendReply.Web.Client.Localization;

/// <summary>
/// The text of the simulator: the menu that sets a case up (a customer, what they bought, the email
/// they write) and the screens of customers and of writing as one, in English and Spanish.
/// </summary>
public sealed record SimulatorLabels(
    string Section,
    string NavCustomers,
    string NavWrite,
    string CustomersTitle,
    string NoCustomers,
    string PickCustomer,
    string OrdersOf,
    string NoOrdersYet,
    string OneOrder,
    string ManyOrders,
    string WriteAsThem,
    string WriteTitle,
    string WriteAs,
    string PickWriter,
    string From,
    string To,
    string Subject,
    string Message,
    string Send,
    string Sending,
    string Sent,
    string TheirOrders,
    string TheirEmails,
    string NoEmails,
    string WriteHint)
{
    public static SimulatorLabels For(string code) => code == "es" ? Es : En;

    public string OrderCount(int count) => count == 1 ? OneOrder : string.Format(System.Globalization.CultureInfo.InvariantCulture, ManyOrders, count);

    public static readonly SimulatorLabels En = new(
        Section: "Simulator",
        NavCustomers: "Customers",
        NavWrite: "Write as a customer",
        CustomersTitle: "Customers",
        NoCustomers: "No customers yet. Create one with New customer.",
        PickCustomer: "Pick a customer to see what they bought.",
        OrdersOf: "Orders",
        NoOrdersYet: "This customer has no orders yet.",
        OneOrder: "1 order",
        ManyOrders: "{0} orders",
        WriteAsThem: "Write as this customer",
        WriteTitle: "Write as a customer",
        WriteAs: "Write as",
        PickWriter: "Pick the customer who writes to support.",
        From: "From",
        To: "To",
        Subject: "Subject",
        Message: "Message",
        Send: "Send",
        Sending: "Sending...",
        Sent: "Email sent. It shows up in the inbox in a few seconds.",
        TheirOrders: "What they bought",
        TheirEmails: "Their emails to support",
        NoEmails: "This customer has not written yet.",
        WriteHint: "The email goes to support as the customer's own would: the agent drafts the reply and the policy decides whether a person reviews it.");

    public static readonly SimulatorLabels Es = new(
        Section: "Simulador",
        NavCustomers: "Clientes",
        NavWrite: "Escribir como cliente",
        CustomersTitle: "Clientes",
        NoCustomers: "Aún no hay clientes. Crea uno con Nuevo cliente.",
        PickCustomer: "Elige un cliente para ver lo que compró.",
        OrdersOf: "Pedidos",
        NoOrdersYet: "Este cliente aún no tiene pedidos.",
        OneOrder: "1 pedido",
        ManyOrders: "{0} pedidos",
        WriteAsThem: "Escribir como este cliente",
        WriteTitle: "Escribir como cliente",
        WriteAs: "Escribir como",
        PickWriter: "Elige el cliente que le escribe a soporte.",
        From: "De",
        To: "Para",
        Subject: "Asunto",
        Message: "Mensaje",
        Send: "Enviar",
        Sending: "Enviando...",
        Sent: "Correo enviado. Aparece en la bandeja en unos segundos.",
        TheirOrders: "Lo que compró",
        TheirEmails: "Sus correos a soporte",
        NoEmails: "Este cliente aún no ha escrito.",
        WriteHint: "El correo llega a soporte como el del propio cliente: el agente redacta la respuesta y la política decide si la revisa una persona.");
}
