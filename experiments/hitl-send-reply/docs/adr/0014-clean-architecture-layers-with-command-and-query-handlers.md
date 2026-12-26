# 0014. Clean Architecture layers, with command and query handlers

Status: Accepted

## Decision

The backend is split into four layers, one project each, and a host that only composes them:

```
HitlSendReply.Api  host: composition only (Program.cs), OpenAPI at runtime
  ├─► HitlSendReply.Common.Infrastructure            the event bus between modules
  ├─► HitlSendReply.Modules.Replies.Presentation    minimal API endpoints, one IEndpoint per aggregate
  │     └─► HitlSendReply.Modules.Replies.Application
  └─► HitlSendReply.Modules.Replies.Infrastructure  MAF agent and runner, LLM judges, model client, EF Core stores (in-memory without a database), scripted demo
        └─► HitlSendReply.Modules.Replies.Application  one folder per use case, policy orchestration, review, ports
              ├─► HitlSendReply.Modules.Replies.IntegrationEvents  what the module tells other modules; plain data
              └─► HitlSendReply.Modules.Replies.Domain  the Run and Ticket aggregates, value objects, domain
                                                        events, publishing rules, fact checking; no packages
```

Each module layer references the common layer of the same name (HitlSendReply.Common.Domain,
.Application, .Presentation): the DDD base types and Result/Error; the handler interfaces, the
decorators, the domain event dispatcher and the event bus contracts; IEndpoint and Result →
ProblemDetails. The host references HitlSendReply.Common.Infrastructure, the event bus on Wolverine;
a module's Infrastructure uses its outbox when it saves. Common never references a module. The
Notifications module has the same five projects. Where the data lives and how events travel:
[0015](0015-postgres-schema-per-module.md) and [0016](0016-wolverine-for-module-messaging.md).

- Each use case is a command or a query with its handler (`ICommand`/`ICommandHandler`,
  `IQuery`/`IQueryHandler`) and returns `Result`/`Result<T>` with a typed `Error`. Expected refusals
  (unknown run, review still starting, an edited reply that breaks a rule) are results, not
  exceptions. Handlers are registered by assembly scan and wrapped by three decorators: validation
  (FluentValidation), logging and exception handling.
- Application holds only `Abstractions/` (the ports) and use cases, as in the reference templates
  (Milan Jovanović's Clean Architecture template and its modular monolith course). The use cases:
  `ReceiveInboundEmailCommand`, `ReviewRunCommand`, `GetRunQuery`, `ListTicketsQuery`, and the ones the
  agent adapter sends: `EvaluateReplyCommand`, `SendReplyCommand` and
  `ApplyVerdictCommand` (which also refuses an edit that breaks a rule). Each sits in its own folder under its aggregate (`Runs/ReviewRun/`,
  `Publishing/SendReply/`, `Tickets/ListTickets/`) with the command or query, validator and handler in
  separate files. Grouped by aggregate, not by
  `Commands/` and `Queries/`: what changes together stays together.
- Each piece sits in the layer of what it is. The deterministic publishing rules (ticket,
  permissions, duplicate, prior rejection, facts, handoff) are pure domain (`Domain/Services/PublishRules`);
  `PublishPolicy` is a domain service with its interface (`IPublishPolicy`), like `FollowerService`
  in the reference course: it loads the ticket and history through domain ports (`ITicketRepository`,
  `IReplyGateway`, `IReviewHistory`, `IReplyJudge`), applies the rules and asks the judge, and has no
  effects. The handlers do the effects (audit, ledger, send). The approval ledger is a store: a port (`IApprovalLedger`) with a
  Postgres adapter and an in-memory one for tests.
- The domain holds aggregates, entities and value objects, on the base types in
  `Common.Domain` (`AggregateRoot<TId>`, `Entity<TId>`, `ValueObject`, domain events), as in the
  reference codebase. `Ticket` is the aggregate root and `Order` its entity; the policy's inputs and
  outputs (`ProposedReply`, `ReplyKey`, `PolicyDecision`, `JudgeSignal`, `HumanVerdict`, ...) are
  value objects. Each has a private constructor and a factory. Records are for messages: commands,
  queries and DTOs.
- Ordered as in the Clean Architecture template the layout follows: `Abstractions/` has one folder
  per port with the records and enums that port carries (`Agent/IReplyRun` with `ReplyRunStatus`), and
  Presentation has one endpoint class per aggregate in its folder (`Runs/RunsEndpoints`), with a
  route group that sets the prefix and the OpenAPI tag once and one route per use case, each a
  method named after it (`ReviewRun`). The common projects stay one per layer because more modules
  will be added.
- A run is the `Run` aggregate (`Domain/Runs`): its status, the reviews waiting for a person,
  the replies sent and the verdicts. It decides whether a review can be taken (`CanReview`) and
  raises `ReplySent`, a class on `DomainEvent` in its own file next to the aggregate, as in the
  reference codebase. Its only handler translates it into `ReplySentIntegrationEvent`; approvals and
  rejections raise no event while nothing in the module reacts to them (the audit records them). The agent still drafts and pauses
  (Microsoft Agent Framework, behind `IReplyRun`); after each start or resume the use case copies
  where it stopped onto the run (`Advance`) and saves it; the repository dispatches the events in
  process (`IDomainEventDispatcher`) inside the save's transaction. The
  audit log stays as it is: it also records policy decisions and refusals, which change no state.
- Domain declares its interfaces in `Domain/Abstractions`, like Application does: `Repositories/`
  (`IRunRepository`, `ITicketRepository`, `ITicketDirectory`, `IReviewHistory`), `Gateway/` (`IReplyGateway`),
  `Judge/` (`IReplyJudge`) and `Services/` (`IPublishPolicy`, `ITicketMatcher`). One rule across the
  layers: an implementation sits in a folder named like its interface's folder (`Infrastructure/Gateway`
  for `Abstractions/Gateway`, `Domain/Services` for `Abstractions/Services`, `Infrastructure/Approval` for
  `Application/Abstractions/Approval`). Infrastructure registers everything in `DependencyInjection.cs`.
  The aggregate folders keep only the model. The ports only Application uses (agent, sessions, active
  runs, audit, approvals) stay in `Application/Abstractions`. What a process holds
  while it drives a run (the agent session, the paused agent run, the gate that serializes start and
  resume) is not part of the aggregate: Application reads it through `IActiveRuns`, keyed by run id,
  and Infrastructure keeps it in memory (`InMemoryActiveRuns`). The inbound email log is also a port
  only Application uses (`IInboundEmailLog`), kept in Postgres. Application holds ports and use cases, never state. A run in the repository
  with no active session answers `Runs.NotActive` (409).
- Every handler registers itself (assembly scan) and gets the decorators, the publishing ones
  included. A run stays isolated with one DI scope per run (`DependencyInjection.AddRunScope`): its tickets,
  reply gateway, ledger, audit, review history and policy are scoped, and `Pipeline` opens the scope, sets the
  run's language and judge (`RunContext`) and resolves the handlers from it. The memo that lets the
  framework ask twice about the same call without a second judge call is an agent concern and lives in
  `Infrastructure/Agent/ReplyGate`.
- Domain is split by what each type is. The aggregate folders (`Publishing/`, `Runs/`, `Tickets/`)
  hold only the model: entities, value objects, domain events, enums and error catalogs
  (`DomainModelTests` fails otherwise). Domain services (`PublishPolicy`, `TicketMatcher`, and the
  pure rules `PublishRules` and `FactChecker`) live in `Domain/Services`; the interfaces, in
  `Domain/Abstractions`.
- Modules talk to each other only through integration events. Each module has an
  `IntegrationEvents` project, the only one another module may reference; `ReplySentIntegrationEvent`
  is published by the `ReplySent` domain event handler. `Common.Infrastructure` holds the event bus
  (Wolverine, with its outbox and inbox in Postgres) and registers the handlers of every module (they
  go in the consuming module's `Presentation/Consumers`, on `IIntegrationEventHandler<T>`, never on
  Wolverine).
- Where a class goes between Presentation and Infrastructure is explained in the section below.
- Tests sit in a flat `tests/` folder, one project per module and kind, named
  `HitlSendReply.Modules.<Module>.<Kind>` (the layout of dotnet/eShop): `UnitTests` (no host),
  `IntegrationTests` (the API host, the agent pipeline with a scripted model, events),
  `ArchitectureTests` (its layers) and, for Replies, `Evals` (the judge). Each references only its
  module. `src/` holds only production code.
  `tests/HitlSendReply.ArchitectureTests` checks the rules between projects (modules only through
  integration events, common never knows a module, the UI only through the contract) and
  `tests/HitlSendReply.Inbox.IntegrationTests` the simulated inbox.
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

## Presentation or Infrastructure: what decides

This is the dependency rule of Clean Architecture and of ports and adapters (hexagonal), applied
to where each adapter goes: driving adapters (the ones that call into the application) in
Presentation, driven adapters (the ones the application calls through an interface) in
Infrastructure. The names Presentation and Infrastructure come from Jason Taylor's and Milan
Jovanović's templates; the rule underneath is the standard one.

The layer depends on what the class does, not on how the call arrives (synchronous or
asynchronous, HTTP or a message). Two questions settle it:

1. Does the class touch a concrete technology: a `DbContext`, Wolverine, SMTP, the model, the file
   system? Then it goes in Infrastructure.
2. Does it implement an interface defined somewhere else (a port of Application or Domain, or
   another module's contract)? Then it goes in Infrastructure too: it is an adapter, like a
   repository.

If both answers are no, and all the class does is take something that came from outside the module
and turn it into a command or a query of the module, it is an entry point and it goes in
Presentation. An entry point decides nothing and stores nothing: it translates and dispatches.

In this repository:

| Class | What it does | Layer |
| --- | --- | --- |
| `Runs/RunsEndpoints` | Maps an HTTP request to `ReviewRunCommand` (and the other use cases) | Presentation |
| `Consumers/EmailDeliveredIntegrationEventHandler` | Maps Notifications' event to `MarkDeliveryCommand` | Presentation |
| `Consumers/ReplySentIntegrationEventHandler` | Maps Replies' event to `QueueDeliveryCommand`, then `SendDeliveryCommand` | Presentation |
| `EventBus/IntegrationEventMessageHandler<T>` | The one class Wolverine knows: takes the message from the durable queue and calls the module's handler | Common.Infrastructure |
| `Repositories/RunRepository` | Implements `IRunRepository` with EF Core and the outbox | Infrastructure |
| `Gateway/SmtpEmailSender` | Implements `IEmailSender` with MailKit | Infrastructure |

So an integration event arrives in two parts, one per layer: the transport, which knows Wolverine,
and the translation, which knows only the module's commands. An HTTP request arrives the same way:
ASP.NET Core is the transport, the endpoint is the translation. Replacing Wolverine with another
bus changes the first part and leaves every module's handlers as they are.

### Why the references seem to disagree

The three codebases this layout looks at place similar-sounding classes in different layers. They
apply the same two questions to classes that do different things:

- Evently: `IntegrationEventConsumer` receives from MassTransit and writes the inbox, so it is in
  Infrastructure; `UserRegisteredIntegrationEventHandler` receives the event already read and sends
  a command, so it is in Presentation. Same split as here.
- Normo (the author's codebase): the handlers in `Infrastructure/Consumers` are Wolverine handlers
  (Wolverine finds them by convention) and write the `DbContext` themselves, without a command.
  They touch technology, so Infrastructure is right for them.
- The modular monolith course (RunTrackr, `after/`): `UsersApi` implements `IUsersApi`, the
  contract other modules call synchronously, and reads `UsersDbContext` directly. It implements an
  interface and touches the database, so it is in `Users.Infrastructure`.

None of them puts a class in Infrastructure because the call is asynchronous, or in Presentation
because it is synchronous.

### If a module ever needs a synchronous answer from another

Today none does: Replies learns how a delivery went from Notifications' events. If one ever needs
to ask (for example, the attempts of a delivery, on screen, at that moment), the asked module
publishes a project of its own with the interface and its DTOs (`<Module>.PublicApi`, with
`I<Module>Api`) and implements it in its Infrastructure (`PublicApi/<Module>Api`), reading its own
`DbContext` with a projection or dispatching one of its queries. The asking module references only
that project, as it references only `IntegrationEvents` today, and `SolutionTests` must allow
exactly that. A synchronous call couples the two modules at runtime (the asked one must be up and
answer in time), so events remain the default and the API is for reads that cannot wait.

## Alternatives discarded and why

- One endpoint class per use case, as in the reference course (it was the layout until December
  2026). It mirrors the use case folders of Application, but with three or four routes per
  aggregate each file was mostly usings and a class around five lines, and the prefix and the tag
  were repeated in every file. A class per aggregate keeps them in one place; if an aggregate grows
  many use cases, it can be split again.
- Pure vertical slices (one folder per feature, no layers). Slices make a change local, but the
  thesis here is that the code decides and the LLM cannot approve. That is easiest to keep when the
  compiler and the architecture tests stop Domain and Application from referencing a model framework.
- Layers by folders inside one project. Cheaper, but only a test guards the rule; with projects the
  compiler refuses the reference.
- MediatR. The handlers are resolved directly from DI; there is nothing a mediator adds here.

## Evidence

`LayerTests` (in the module's ArchitectureTests) checks the compiled assemblies: Domain references only the common domain; Application references
no adapter, no ASP.NET Core and no model framework; Presentation references Application and no
adapter; Infrastructure references no endpoint and no host; IntegrationEvents references only the common
application. `SolutionTests` checks the rules between projects. A guard test checks the rule is not
vacuous (the agent adapter does depend on MAF). `RunTests` covers the run aggregate (which reviews it
takes, one ReplySent per delivery, the delivery status each report leaves) and `DomainEventRegistrationTests` that the host
finds a handler for each event; `IntegrationEventTests` that a delivery reaches a handler in another
assembly as `ReplySentIntegrationEvent`, and `InactiveRunTests` the 409 for a run without its session.
The full suite and the browser smoke pass on the
new layout (see `tests/last-run.txt`).
