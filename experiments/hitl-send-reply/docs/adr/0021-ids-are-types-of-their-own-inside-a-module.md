# 0021. Ids are types of their own inside a module

Status: Accepted

## Context

Every id in the domain was a `Guid` or a `string`: `Run.Start(string id, string ticketId, ...)`,
`Order.Create(Guid id, Guid customerId, ...)`. Two arguments of the same type next to each other
compile in either order, and the method that checks a reply against its run compared two strings
(`reply.TicketId` with `run.TicketId`) with nothing saying both were ticket ids. The rule that a
ticket id typed by a model matches whatever its case lived in five places, each with its own
`ToUpper` or `OrdinalIgnoreCase`.

## Decision

Each aggregate's id is a `readonly record struct` in the domain of its module, marked with
`IEntityId` (`Common.Domain`):

| Id | Wraps | Module |
|---|---|---|
| `OrderId`, `CustomerId` | `Guid` | Orders |
| `DeliveryId` | `Guid` | Notifications |
| `RunId`, `TicketId` | `string` | Replies |

The type stops at the edge of the module. HTTP contracts, integration events, the arguments a model
writes in a tool call and the rows of the record stores (audit, approvals, sent replies) keep the
plain value; the endpoint, the event handler or the tool wraps it on the way in and reads `.Value`
on the way out. The JSON the browser gets did not change.

In the database nothing changed either: each `DbContext` declares one converter per id in
`ConfigureConventions`, so keys and foreign keys are still `uuid` and `text` columns. There is no
migration, and a test per module holds that (`The_model_matches_the_last_migration`).

`TicketId.Matches` is the one place that says two ids name the same ticket however they were typed.
Equality stays exact: a stored id is never confused with how someone wrote it.

A delivery keeps `RunId` and `TicketId` as `string`: they are ids of another module, known to
Notifications only as text that came in an integration event.

## Alternatives discarded and why

- **An implicit conversion from the plain value.** It removes the `new TicketId(...)` at the edges,
  and with it the point: a string would again fit where any id is expected.
- **One generic `Id<T>`.** Less code, but `Id<Order>` in a signature pulls the entity type along,
  and the Replies ids are text, not `Guid`.
- **A source generator or a library for the ids.** Five small structs do not pay for a dependency.
- **Typed ids in the contracts too.** The contracts are shared with the browser and reference
  nothing in the solution (ADR 0020); a module's domain type must not leave the module.

## Consequences

- Passing a run id where a ticket id goes no longer compiles.
- An id is not ordered by itself: code that sorts by id sorts by `.Value` (in memory) or lets the
  database do it.
- A query that needs a text function on a converted column reads it as text with a cast
  (`TicketRepository.FindAsync`).
- Every edge writes the conversion by hand. It is the price of knowing where the module ends.
