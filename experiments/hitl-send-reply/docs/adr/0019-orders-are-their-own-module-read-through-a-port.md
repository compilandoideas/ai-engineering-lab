# 0019. Orders are their own module, and Replies reads them through a port

Status: Accepted

## Context

The experiment started with five orders written in code: one per sample ticket, embedded in the
ticket row and seeded by a migration. Trying it by hand showed the limit at once: nobody could
create an order and ask about it, a customer had exactly one order, and an order had no products.
The fact checker could only ever be tried against the same five records.

## Decision

A third module, **Orders**, is the system of record for customers and what they bought: `Customer`
(name, address, language) and `Order` (number unique per customer, status, dates, lines with name,
quantity and unit price; the total is the sum of the lines). Its own schema (`orders`), its own
endpoints (`/api/customers`, `/api/orders`) and a screen in the support web to create both.

**Replies stores no orders.** A ticket keeps who the customer is, the channel and the language.
Each time a ticket is loaded, its customer's orders are read through `IOrderCatalog`, a port the
Orders module implements over its repositories (first in `Common.Application/Orders`; since
[ADR 0020](0020-a-module-is-asked-through-its-public-api-project.md) in the module's own
`HitlSendReply.Modules.Orders.PublicApi`). So an
order created a minute ago is what the agent reads, what the fact checker compares against and
what the judge is shown; there is no copy to fall out of date.

**A new customer gets a ticket.** Orders publishes `CustomerCreatedIntegrationEvent`; Replies
handles it and opens an email ticket in the customer's language (`OpenTicket`, idempotent by
address). A sender with no customer still has no ticket.

**The checks follow.** The fact checker takes all the customer's orders: a reply that names an
order is checked against that order only; one that names none, against all of them. An order
number that is not the customer's is an issue. Amounts may be an order's total, a product's price
or a line's subtotal. A product is recognized by its exact name, and a quantity written before it
must match. The agent gets `get_order` (one order with its products, looked up inside the ticket's
customer, never across customers) next to `get_ticket`.

The customer's mail client reads the ticket and orders of the one address it writes from
(`GET /api/tickets/by-address`), the only route the API opens to that origin.

## Alternatives discarded and why

- **Grow the Replies module** (orders as part of the ticket, with a screen to edit them). Fewer
  projects, but Replies would own two things: deciding what may be sent and being the store's
  record. In a real system the record is somebody else's; the port is where that boundary shows.
- **A separate service** (as the Inbox one). Honest about "another system", but it adds a process,
  a database and an HTTP client to an experiment whose subject is the approval, not the store.
- **Copy the orders into Replies on an event** (a read model). The fact checker would compare
  against a copy that can lag behind the record: the one failure this experiment exists to avoid.
  Reading at load time costs a query and cannot be stale.
- **A product catalog.** Lines are typed by hand. A catalog adds screens and nothing to the question
  the experiment asks.

## Consequences

- The sample data lives twice on purpose: `SampleOrders` (Orders, seeds the database) and
  `SampleTickets` (Replies, for tests and evals that run without the Orders module). An integration
  test fails if they drift.
- Replies cannot answer about orders if the Orders module is down. In one process that is not a
  case; split into services it would need a timeout and a decision (escalate to a person).
- Changing an order's status and its history are not built: the next step for the simulator.
