namespace HitlSendReply.Common.Domain;

/// <summary>
/// Marks the identity of an entity as a type of its own (OrderId, TicketId), so the compiler refuses
/// one kind of id where another is expected. Outside the domain it travels as the value it wraps.
/// </summary>
public interface IEntityId;
