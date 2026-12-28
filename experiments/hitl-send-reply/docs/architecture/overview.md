# Architecture overview

The product is two processes (the Agent API and the Web for the support team). Around it, two more
stand for the outside world: the Inbox service (the email provider) and the customer's mail. Aspire
(`HitlSendReply.AppHost`) starts them with Postgres and Mailpit. The product, one direction of dependency:

```
Browser (Blazor WebAssembly)            the support team's screens; know only the HTTP contract (Contracts)
   │  /api/..., /mailbox/...  same origin
   ▼
Web server (HitlSendReply.Web)          serves the client, holds no data; YARP forwards /api to "https+http://api"
   │  /api/...                          (the future BFF: the access token is added here, never in the browser)
   │                                    and /mailbox to the Inbox service
   ▼
Agent API (HitlSendReply.Api)  runs, reviews, catalog; OpenAPI at /openapi/v1.json
   │  in process
   ▼
Replies module                          agent (MAF), publish policy, judge, runs
   │  integration events (Wolverine: outbox and inbox in Postgres)
   ▼  ▲
Notifications module                    one delivery per sent email ── SMTP ──► Mailpit (keeps it, delivers nothing)

Postgres, database "hitl": schemas replies, notifications, wolverine (the event bus)
```

The outside world ([ADR 0017](../adr/0017-inbound-email-by-polling-the-mail-server.md)):

```
Customer mail (HitlSendReply.Customer)  WebAssembly, no server, :5110; writes to support@example.com and
   │  Mailpit send API                  reads the replies, through Mailpit's HTTP API
   ▼
Mailpit (:8025)                         every email, both ways; its API answers the customer's origin only
   ▲  polls unread mail to support every 2 s
Inbox service (HitlSendReply.Inbox)     the email provider: saves each email (database "inbox"), hands it
   │  POST /api/inbound-emails          to the Agent API's webhook, keeps the replies waiting for a person
   ▼
Agent API
```

Both modules run in the Agent API process and talk only through integration events. Storage:
[ADR 0015](../adr/0015-postgres-schema-per-module.md); messaging:
[ADR 0016](../adr/0016-wolverine-for-module-messaging.md).

Inside one run (detail in [hitl-flow.md](hitl-flow.md)):

```
customer message ──► Agent (LLM) ──► send_reply(ticketId, text)
                                         │  every call pauses (tool requires approval)
                                         ▼
                         Publish policy (application code), in order:
                           1. ticket exists, open          ── no ──► BLOCK (no human)
                           2. agent may reply on channel   ── no ──► BLOCK
                           3. same text already sent?      ── yes ─► BLOCK
                              same text a reviewer rejected? ── yes ─► BLOCK
                              any earlier rejection on ticket? ── yes ─► HUMAN
                           4. every date / amount / order id / status
                              in the text matches the record ── no ─► HUMAN
                           5. LLM judge: commitment, fault, legal,
                              ambiguity, unsure, error, timeout ──► HUMAN
                           all pass ─────────────────────────────► AUTO-SEND
                                         │
            HUMAN sees exact text + recipient + channel; approves once, or rejects with a reason
                                         │  (reason goes back to the agent, which may rewrite;
                                         │   a rewrite is a new call and runs the whole policy again)
                                         ▼
               send_reply: recipient & channel from the ticket, idempotency key,
               refuses any text not authorized byte-for-byte, writes the audit log
```

## How the work arrives

A customer writes from their own mail (the customer's web) to `support@example.com`; the email
lands in Mailpit. The Inbox service, which stands for the email provider, reads it from there and
does what an inbound-email webhook integration does:

```
Customer mail ─► Mailpit ─► Inbox service: MailboxPoller (every 2 s, unread mail to support, oldest first)
                              │  IMailboxSource (Mailpit's REST API; IMAP or Gmail would be another one)
                              │  already saved (from, Message-ID)? mark read, done
                              ▼
                         save InboundEmail in database "inbox" (status Received), then mark read
                              │
                              ▼  IInboundEmailNotifier
                         now:   POST /api/inbound-emails  { emailId, from, subject, body, receivedAt }
                         later: publish to a queue; its consumer sends the same ReceiveInboundEmailCommand
                              │
                              ▼  Agent API
                         match the ticket (sender address, else "T-1002" in the subject)
                         register a run and answer 202 at once; the agent drafts in the background
                         (run status Starting ─► policy ─► auto-send / human / block, or Failed)
                              │
                              ▼
Inbox, like a mail client: the list on the left, the open email on the right and, under it,
the agent's reply. When the policy sends it to a person, the reply is kept in email_replies
(Pending) until the person approves, edits or rejects it.
```

- **The simulator writes the same way.** "Write as a customer" in the support web posts to
  `POST /mailbox/emails` on the Inbox service, which saves nothing: it checks the email (one sender
  address, a one-line subject, a text body) and sends it by SMTP to `support@example.com` with
  `DemoMailer`, as the demo emails are. The poller then reads it from Mailpit like any other.
- **Save first, then mark read, then notify.** A failure at any step leaves the email to be read
  again; the `Message-ID` (unique per sender) keeps it from being received twice. If the Agent API
  cannot be reached, the email stays in the inbox as `NotifyFailed` with the error, and Retry hands
  it over again. It is never lost. An email that keeps failing to save is set aside after five tries.
- **The webhook does not wait for the model.** It answers 202 as soon as the run is registered,
  the way inbound-email providers expect, so a slow model cannot time the call out. If starting
  fails (the model is down), the run is `Failed` with the reason and the row shows it.
- **Idempotent by email id.** A provider (or a queue) that delivers twice starts one run.
- **The reply goes to the ticket, not to the email.** A forged From with a ticket id in the
  subject starts a run on that ticket, and the draft is still addressed to the ticket's customer
  (`A_forged_sender_cannot_change_who_receives_the_reply`).
- **Without a model key**, the designed scenario for the matched ticket plays the agent, so the
  whole flow works offline. With a key, the real agent and judge answer.
- **The reply waiting for a person is kept in Postgres.** `email_replies` holds one row per review
  the policy asked for: the agent's draft, the status (`Pending`, `Approved`, `Rejected`), who
  decided, the reason, when, the text that reached the customer and whether the person edited it.
  A rejection makes the agent rewrite, and the rewrite is a new row. Only a pending row takes a
  decision, so the first one is the one kept. A background service (`PendingReplyTracker`) reads
  the runs in progress every 2 seconds, so a reply is stored even when nobody has the inbox open.
- **Rows follow the run.** The list reloads every 6 seconds, so new email shows up by itself, and
  every 2 seconds while a row is in progress (no SignalR needed). The API saves runs in Postgres but keeps agent sessions in memory: after it
  restarts, a run that was still open is closed as failed with the reason, and its row shows it.

Because the webhook answers at once, the Inbox service gives it 5 seconds and one retry: when the
API is down the email shows `NotifyFailed` after about 11 seconds. The background start lives in
the API process; a queue is the next step when runs must survive a restart, and only
`IInboundEmailNotifier` and the consumer change.

![Inbox with an email waiting for review](../images/inbox-awaiting-1440-light.png)

## How a sent reply reaches the customer

When `send_reply` goes through, the reply leaves the Replies module as an event and comes back as
a delivery status:

```
Replies     Run.Advance records the sent reply (Queued) and raises ReplySentDomainEvent
              │  RunRepository: one DbContext enrolled in Wolverine's outbox; dispatches the domain
              │  events in that scope; ReplySentDomainEventHandler publishes ReplySentIntegrationEvent
              │  (IEventBus); run and message commit together (SaveChangesAndFlushMessagesAsync)
              ▼
Wolverine   inbox, durable local queue; a handler that throws is retried after 0.5 s, 2 s, 5 s
              ▼
Notifications  ReplySentIntegrationEventHandler (Presentation/Consumers), email channel only:
              QueueDelivery: Delivery Queued, unique (run, ticket, text hash): a repeat finds it
              SendDelivery:  SMTP (MailKit, STARTTLS unless it is Mailpit), from support@example.com,
                             subject "Re: <subject of the email>", body as text and HTML from the
                             Scriban templates: layout.{txt,html}.sbn with the words of the
                             ticket's language (reply.<en|es>.sbn; English when a language has none)
                             ok ──► Delivered            refused ──► attempt counted; the third ──► Failed
              DeliveryRepository commits the delivery with EmailDelivered / EmailFailedIntegrationEvent
              ▼
Replies     Email{Delivered,Failed}IntegrationEventHandler (Presentation/Consumers) ──► MarkDeliveryCommand:
              waits for the run's gate if this process still drives it, then Run.RecordDelivery
              (the first report stands) and saves; the run's sent replies live in replies.runs.sent (jsonb)
              ▼
Inbox       the sent reply shows a chip: Queued, Delivered or Failed (with the reason); MailReply reads
            the run every second while an email is still Queued
```

The integration events are the only contact between the modules: Notifications references
`Replies.IntegrationEvents`, and Replies references `Notifications.IntegrationEvents`. What can still
go wrong (an email sent twice, a reply recorded before it is published) is in
[limits.md](../limits.md).

## Layout

```
src/frontend/api/HitlSendReply.Api/   the host: Program.cs composes common and every module; OpenAPI and Scalar
src/backend/common/               what every module shares, one project per layer; never references a module
  HitlSendReply.Common.Domain/        Entity, AggregateRoot, ValueObject, IEntityId (each aggregate's id is a
                                      type of its own, ADR 0021), domain events, Result, Error,
                                      ErrorType, ValidationError; no packages
  HitlSendReply.Common.Application/   Messaging/ (ICommand, IQuery, handlers, domain event handlers and the
                                      dispatcher, run in the scope of the save), EventBus/ (IEventBus, integration events and
                                      their handlers), Behaviors/ (validation, logging, exception
                                      decorators), AddApplication (scans each module's handlers)
  HitlSendReply.Common.Infrastructure/ EventBus/ (WolverineEventBus, IntegrationEventMessageHandler<T>: the only
                                      handler Wolverine sees), AddInfrastructure (Wolverine, its outbox and inbox
                                      in the "wolverine" schema, and every module's integration event handlers)
  HitlSendReply.Common.Presentation/  Endpoints/ (IEndpoint, discovery), Results/ (Result -> ProblemDetails),
                                      Exceptions/ (GlobalExceptionHandler)
src/backend/modules/Replies/      the Replies module, one project per layer (HitlSendReply.Modules.Replies.<Layer>)
  .Domain/          no packages: aggregates, entities, value objects and domain events on Common.Domain.
                    Abstractions/ (the domain's interfaces: Repositories/ IRunRepository, ITicketRepository,
                    ITicketDirectory, IReviewHistory; Gateway/ IReplyGateway; Judge/ IReplyJudge; Services/
                    IPublishPolicy, ITicketMatcher), Services/ (the domain services: PublishPolicy, which applies the rules and
                    asks the judge; PublishRules and FactChecker, the deterministic rules, pure; TicketMatcher),
                    and one folder per aggregate with only the model (DomainModelTests checks it):
                    Runs/ (Run aggregate root: status, pending reviews, sent replies; RunErrors; event
                    ReplySent), Tickets/ (Ticket aggregate root, Order entity,
                    AgentPermissions), Publishing/ (value objects: proposed reply, idempotency key, policy
                    decisions, judge signal, human verdict, fact check result)
  .Application/     no framework or model. One folder per aggregate and, inside, one folder per use case with
                    its command or query, validator and handler in separate files: Runs/ (ReceiveInboundEmail/,
                    ReviewRun/, MarkDelivery/ (records what Notifications reported), GetRun/ with RunDtoMappings, the hand-written
                    ToDto extensions as in Bkti; commands answer with no body),
                    each event handler with the use case that raises it (SendReply/ publishes
                    ReplySentIntegrationEvent),
                    Tickets/ (ListTickets/), Publishing/ (the use cases the agent adapter sends: EvaluateReply/,
                    SendReply/, ApplyVerdict/), Abstractions/ (the ports, one folder per port with the
                    types it carries: Agent/, Sessions/, Runs/ (IActiveRuns, IInboundEmailLog), Audit/, Approval/;
                    the repositories and the policy's ports are in Domain), and Services/ (ActiveRun:
                    what the process holds while it drives a run, and its error). Nothing loose; an
                    architecture test enforces it
  .Infrastructure/  the adapters, one folder per concern as in Milan Jovanović's templates, each named like
                    the folder of the interface it implements (Application/Abstractions or Domain/Abstractions):
                    Agent/ (MAF agent, tools, resumable runner, ReplyGate: one decision per call), Approval/
                    (ledger), Audit/, Judge/ (LLM judges), Gateway/ (reply gateway), Repositories/ (runs, tickets,
                    review history; sample tickets; RunRepository saves through Wolverine's outbox), Database/
                    (RepliesDbContext, schema "replies", one configuration per table, migrations; tickets seeded),
                    Runs/ (active runs in memory, inbound email log), Sessions/ (Pipeline
                    opens one DI scope per run and wires the agent; RunContext; RunSessionFactory), Llm/ (model
                    settings), Scripted/ (no-key demo), and DependencyInjection.cs at the root
                    (AddRepliesModule: EF Core stores with the "hitl" database, in-memory ones without it;
                    AddRunScope; PrepareRepliesDatabaseAsync). Each store has an in-memory twin for tests
  .Presentation/    one internal sealed IEndpoint per aggregate, in the folder the aggregate has in Application
                    (PresentationTests checks it): Runs/RunsEndpoints (ReceiveInboundEmail, GetRun, ReviewRun),
                    Tickets/TicketsEndpoints (ListTickets); a route group per class sets the prefix and the
                    tag; Tags, one per aggregate (Runs, Tickets). Consumers/: what the module takes from
                    the queue, other modules' integration events: EmailDelivered- and
                    EmailFailedIntegrationEventHandler (send MarkDelivery), CustomerCreatedIntegrationEventHandler
                    (sends OpenTicket). A ticket holds no orders: they are read from the Orders module through
                    IOrderCatalog (Orders.PublicApi) each time a ticket is loaded (ADR 0019)
  .IntegrationEvents/ what the module tells other modules (ReplySentIntegrationEvent); plain data, the only
                    project of the module another module may reference
src/backend/modules/Orders/ the Orders module, the same five projects (HitlSendReply.Modules.Orders.<Layer>): the system of record
  .Domain/          Customers/ (Customer: name, unique address, language), Orders/ (Order with its OrderLines, status,
                    dates, total = sum of the lines), Abstractions/Repositories/
  .Application/     Customers/ CreateCustomer/ (publishes CustomerCreatedIntegrationEvent), ListCustomers/;
                    Orders/ CreateOrder/ (number unique per customer, next free one when missing), ListOrders/, GetOrder/
  .Infrastructure/  Database/ (OrdersDbContext, schema "orders", migrations; sample customers and orders seeded),
                    Repositories/ (Postgres and in memory), Catalog/OrderCatalog (IOrderCatalog: how other
                    modules read orders), Seeding/SampleOrders
  .Presentation/    Customers/CustomersEndpoints, Orders/OrdersEndpoints
  .IntegrationEvents/ CustomerCreatedIntegrationEvent (Replies opens the customer's ticket on it)
  .PublicApi/       IOrderCatalog, OrderFacts, OrderLineFacts: what another module may ask Orders. With
                    IntegrationEvents, the only projects of a module another module may reference (ADR 0020)
src/backend/modules/Notifications/ the Notifications module, the same five projects (HitlSendReply.Modules.Notifications.<Layer>)
  .Domain/          Deliveries/ (Delivery aggregate root: Queued, Delivered or Failed, attempts, last error; its
                    events and errors), Abstractions/ (Repositories/ IDeliveryRepository, Gateway/ IEmailSender)
  .Application/     Deliveries/ QueueDelivery/ (idempotent by run, ticket and text hash), SendDelivery/ (one attempt;
                    the domain event handlers that publish EmailDelivered / EmailFailedIntegrationEvent)
  .Infrastructure/  Database/ (NotificationsDbContext, schema "notifications", table deliveries, migrations),
                    Repositories/ (DeliveryRepository through the outbox), Gateway/ (SmtpEmailSender on MailKit,
                    ReplyEmail: the message from the Scriban templates in Templates/, a text and an HTML
                    layout (tables and inline styles, for mail clients) and the words of each language,
                    the reply escaped; SmtpOptions: STARTTLS by default, plain text only for Mailpit), DependencyInjection.cs
  .Presentation/    Consumers/ReplySentIntegrationEventHandler: queues the delivery, then sends it
  .IntegrationEvents/ EmailDeliveredIntegrationEvent, EmailFailedIntegrationEvent
src/shared/HitlSendReply.Contracts/  request and response records shared by the API and the UI, one folder per module
                                     (Replies/InboundEmails, Runs, Tickets), one type per file; references nothing
src/frontend/web/HitlSendReply.Web/        serves the client, forwards /api (future BFF) and /mailbox with YARP; no data
src/frontend/web/HitlSendReply.Web.Client/ the screens: Pages/Inbox (the mail-style inbox) and the simulator's
                                           Customers, Orders and Write; Components/, Api/, Mailbox/, Localization/
src/external/                     the outside world, not the product; each knows at most the HTTP contract
  HitlSendReply.Inbox/            the email provider: Ingestion/ (IMailboxSource, MailpitMailboxSource, MailboxPoller,
                                  InboxIngestion), Mailbox/ (InboundEmail, EmailReply, MailboxDbContext + migrations,
                                  database "inbox"; webhook notifier, PendingReplyTracker, /mailbox endpoints,
                                  OutgoingEmail: what the simulator may send),
                                  Seeding/ (the demo emails, sent by SMTP with DemoMailer)
  HitlSendReply.Customer/         the customer's mail: Blazor WebAssembly with no server; Mail/MailpitClient sends and
                                  lists through Mailpit's HTTP API
tests/HitlSendReply.Modules.Replies.UnitTests/         no host: the Run aggregate, the publishing policy, fact checking,
                                                       the judges with fake models
tests/HitlSendReply.Modules.Replies.IntegrationTests/  wired: the API through WebApplicationFactory, inbound email, the seven
                                                       designed scenarios (Support/, EN and ES) on the agent pipeline with a
                                                       scripted model, domain and integration events
tests/HitlSendReply.Modules.Replies.ArchitectureTests/ the dependency rule between the module's layers
  (Replies.IntegrationTests/Database/)                 the stores, the outbox and the delivery reports against Postgres
                                                       in Testcontainers
tests/HitlSendReply.Modules.Notifications.{UnitTests,IntegrationTests,ArchitectureTests}/  the Delivery aggregate and its
                                                       use cases; delivery end to end (Postgres, Wolverine, a fake mail
                                                       server); the module's layers
tests/HitlSendReply.Modules.Replies.Evals/             the judge through the full policy on its datasets/: deterministic tests
                                                       (scripted judge) and the quality gate (real model, blind set vs its
                                                       baseline.json, only with LAB_EVAL=1)
  datasets/                                            drafts.<lang> (development) and blind.<lang> (never used to tune)
  baseline.json                                        the judge's accepted numbers on the blind set
tests/HitlSendReply.ArchitectureTests/                 the rules between projects: modules only through integration events,
                                                       common never knows a module, the UI only through the contract, the
                                                       Web holds no database, the outside world shares only the contract
tests/HitlSendReply.Inbox.IntegrationTests/            the Inbox service against Postgres and Mailpit in Testcontainers
                                                       (skipped, with the reason, without Docker)
tests/HitlSendReply.Web.UnitTests/                     the screens' own logic (how a sender is shown)
HitlSendReply.AppHost/            Aspire: postgres (database "hitl": schemas replies, notifications and wolverine for the
                                  api; database "inbox" for the Inbox service), mailpit (SMTP, API and UI on :8025),
                                  api, web, inbox, customer (:5110)
HitlSendReply.ServiceDefaults/    telemetry, /health and /alive, service discovery, resilience
tests/e2e/smoke.mjs               browser smoke test (Playwright), saves docs/images/
tests/last-run.txt                the last full test run
docs/evaluation/runs/             real-model runs and judge studies, each with its README
docs/                             architecture, ADRs, evaluation, guides, limits; images/ for screenshots
```
