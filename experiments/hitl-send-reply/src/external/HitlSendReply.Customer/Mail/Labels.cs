namespace HitlSendReply.Customer.Mail;

/// <summary>The words on screen, in English and Spanish.</summary>
public sealed record Labels(
    string Language,
    string Title,
    string You,
    string Write,
    string To,
    string Subject,
    string Message,
    string Send,
    string Sending,
    string Sent,
    string FromSupport,
    string YouWrote,
    string Empty,
    string Pick,
    string SentNote,
    string Unreachable)
{
    public static readonly Labels En = new(
        "en",
        "Your mail",
        "You are",
        "Write to support",
        "To",
        "Subject",
        "Your message",
        "Send",
        "Sending…",
        "Sent",
        "Support",
        "You",
        "Nothing yet. Write to support and the reply shows up here.",
        "Pick an email to read it.",
        "Sent to support. The reply shows up in your list.",
        "Mailpit did not answer. Is the app running?");

    public static readonly Labels Es = new(
        "es",
        "Tu correo",
        "Escribes como",
        "Escribir a soporte",
        "Para",
        "Asunto",
        "Tu mensaje",
        "Enviar",
        "Enviando…",
        "Enviado",
        "Soporte",
        "Tú",
        "Todavía nada. Escribe a soporte y la respuesta aparece aquí.",
        "Elige un correo para leerlo.",
        "Enviado a soporte. La respuesta aparecerá en tu lista.",
        "Mailpit no respondió. ¿Está corriendo la app?");
}
