# 0020. A module is asked through its public API project

Status: Accepted

## Context

Replies reads a customer's orders through `IOrderCatalog`, a port the Orders module implements
([ADR 0019](0019-orders-are-their-own-module-read-through-a-port.md)). The port and its two records
lived in `Common.Application/Orders`. That kept Replies away from the Orders types, but it put
knowledge of one module in the layer every module shares: the next port would land there too, and
`Common` would slowly become the list of what each module exposes. Nothing said which module owned
the port, and no test stopped a module from referencing another module's domain or handlers; the
rule only allowed `IntegrationEvents` and nothing checked the Orders module at all.

## Decision

A module has two projects another module may reference, and only those:

- `<Module>.IntegrationEvents`: what the module **tells** (something happened).
- `<Module>.PublicApi`: what the module can be **asked** (a port and plain data).

`HitlSendReply.Modules.Orders.PublicApi` holds `IOrderCatalog`, `OrderFacts` and `OrderLineFacts`.
It references nothing in the solution: no domain type of Orders leaves the module. Orders'
Infrastructure implements the port; Replies' Infrastructure reads it. `Common.Application` no longer
knows there are orders.

Two architecture tests hold it (`tests/HitlSendReply.ArchitectureTests/Layers/SolutionTests.cs`):
a module's layers reference another module only through `.PublicApi` or `.IntegrationEvents`, for
the three modules (Orders was missing from the list), and the public API project references nothing
in the solution.

## Alternatives discarded and why

- **Leave the port in `Common.Application`.** It works with one port. It does not say who owns it,
  and it makes the shared layer grow with every module.
- **Call it `Orders.Contracts`.** The name clashes with `HitlSendReply.Contracts`, the HTTP contracts
  shared with the browser: inside the Orders module `Contracts.Orders` stopped meaning that
  namespace. `PublicApi` says what it is and clashes with nothing.
- **Call the Orders HTTP API from Replies.** Both live in one process; an HTTP hop adds a failure
  mode and latency to every ticket read, for a boundary the compiler can already hold.
- **Copy the orders into Replies by events.** Discarded in ADR 0019: a copy can fall out of date,
  and the fact checker must compare against what the record says now.

## Consequences

- A second port (say, Replies asking Notifications whether an address bounces) has an obvious home.
- If Orders becomes a service of its own, the `PublicApi` project is the client's interface: its
  implementation changes from a repository to an HTTP client, and Replies does not change.
- The rule looks at assembly references. A use that leaves no reference (a `const` of another
  module, inlined by the compiler) is not seen; the project reference it needs would still show in
  review.
