# 0014. Clean Architecture layers, with command and query handlers

Status: Accepted

## Decision

The backend is split into four layers, one project each, and a host that only composes them:

```
HitlSendReply.Api  host: composition only (Program.cs), OpenAPI at runtime
  ├─► HitlSendReply.Modules.Replies.Presentation    minimal API endpoints, one IEndpoint per use case
  │     └─► HitlSendReply.Modules.Replies.Application
  └─► HitlSendReply.Modules.Replies.Infrastructure  MAF agent and runner, LLM judges, model client, in-memory stores, scripted demo
        └─► HitlSendReply.Modules.Replies.Application  one folder per use case, policy orchestration, review, ports
              └─► HitlSendReply.Modules.Replies.Domain  the Run and Ticket aggregates, value objects, domain
                                                        events, publishing rules, fact checking; no packages
```

Each module layer references the common layer of the same name (HitlSendReply.Common.Domain,
.Application, .Presentation): the DDD base types and Result/Error; the handler interfaces, the
decorators and the domain event dispatcher; IEndpoint and Result → ProblemDetails. Common never
references a module.

- Each use case is a command or a query with its handler (`ICommand`/`ICommandHandler`,
  `IQuery`/`IQueryHandler`) and returns `Result`/`Result<T>` with a typed `Error`. Expected refusals
  (unknown run, review still starting, an edited reply that breaks a rule) are results, not
  exceptions. Handlers are registered by assembly scan and wrapped by three decorators: validation
  (FluentValidation), logging and exception handling.
- The use cases: `ReceiveInboundEmailCommand`, `ReviewRunCommand`, `GetRunQuery`, `ListTicketsQuery`,
  each in its own folder under its aggregate (`Runs/ReviewRun/`, `Tickets/ListTickets/`) with the
  command or query, validator and handler in separate files. Grouped by aggregate, not by
  `Commands/` and `Queries/`: what changes together stays together.
- Each piece sits in the layer of what it is. The deterministic publishing rules (ticket,
  permissions, duplicate, prior rejection, facts) are pure domain (`Domain/Publishing/PublishRules`);
  `PublishPolicy` is the application service that loads the ticket and history through ports, applies
  them and asks the judge. The approval ledger is a store: a port (`IApprovalLedger`) with an
  in-memory adapter.
- The domain holds aggregates, entities and value objects, on the base types in
  `Common.Domain` (`AggregateRoot<TId>`, `Entity<TId>`, `ValueObject`, domain events), as in the
  reference codebase. `Ticket` is the aggregate root and `Order` its entity; the policy's inputs and
  outputs (`ProposedReply`, `ReplyKey`, `PolicyDecision`, `JudgeSignal`, `HumanVerdict`, ...) are
  value objects. Each has a private constructor and a factory. Records are for messages: commands,
  queries and DTOs.
- Ordered as in the Clean Architecture template the layout follows: `Abstractions/` has one folder
  per port with the records and enums that port carries (`Agent/IReplyRun` with `ReplyRunStatus`), and
  Presentation has one endpoint class per use case in the folder of its aggregate
  (`Runs/ReviewRun`). The common projects stay one per layer because more modules will be added.
- A run is the `Run` aggregate (`Domain/Runs`): its status, the reviews waiting for a person,
  the replies sent and the verdicts. It decides whether a review can be taken (`CanReview`) and
  raises `ReplySent`, `ReplyApproved` and `ReplyRejected`, which are classes on `DomainEvent`, one
  per file next to the aggregate, as in the reference codebase. The agent still drafts and pauses
  (Microsoft Agent Framework, behind `IReplyRun`); after each start or resume the use case copies
  where it stopped onto the run (`Advance`), records the verdict, and dispatches the events in
  process (`IDomainEventDispatcher`). Their handlers log today; a notification would go there. The
  audit log stays as it is: it also records policy decisions and refusals, which change no state.
- Commands and queries stay in Application, next to their validator and handler. Contracts holds
  only the HTTP requests and responses: the endpoint maps a request to a command. Moving commands to
  Contracts would split each slice and make Contracts (and so the browser client) depend on
  `Common.Application`.
- The agent is a port (`IReplyAgent`, `IReplyRun`): Application starts and resumes a run and never
  sees a Microsoft Agent Framework type. The review rules that used to live in the MAF runner
  (record the verdict, authorize the exact text, send an edit) moved to `Application/Publishing`;
  the runner only relays the answer to the framework.
- The scripted demo and the seven designed scenarios left the API. The demo (no key needed) is an
  adapter in `Infrastructure/Scripted`; the scenario catalog lives with the tests. `POST /api/runs`
  and `GET /api/scenarios` were removed: a run starts only from an inbound email, as in production.
- The base building blocks (`Entity`, `AggregateRoot`, `ValueObject`, the domain events,
  Result/Error, the handler interfaces, the decorators, `IEndpoint`, `ApiResults`,
  `GlobalExceptionHandler`) were reused from an existing .NET codebase of the author,
  with namespaces renamed and three technical changes: `ILogger` scopes instead of Serilog, a module
  tag that does not assume a namespace depth, RFC 9110 links. `ErrorType.Unprocessable` (422) was
  added for the refused edit.

## Alternatives discarded and why

- Pure vertical slices (one folder per feature, no layers). Slices make a change local, but the
  thesis here is that the code decides and the LLM cannot approve. That is easiest to keep when the
  compiler and `LayeringTests` stop Domain and Application from referencing a model framework.
- Layers by folders inside one project. Cheaper, but only a test guards the rule; with projects the
  compiler refuses the reference.
- MediatR. The handlers are resolved directly from DI; there is nothing a mediator adds here.

## Evidence

`LayeringTests` checks the compiled assemblies: Domain references only the common domain; Application references
no adapter, no ASP.NET Core and no model framework; Presentation references Application and no
adapter; Infrastructure references no endpoint and no host. A guard test checks the rule is not
vacuous (the agent adapter does depend on MAF). `RunTests` covers the run aggregate (which reviews it
takes, one ReplySent per delivery, the verdict events) and `DomainEventRegistrationTests` that the host
finds a handler for each event. The full suite and the browser smoke pass on the
new layout (see `tests/last-run.txt`).
