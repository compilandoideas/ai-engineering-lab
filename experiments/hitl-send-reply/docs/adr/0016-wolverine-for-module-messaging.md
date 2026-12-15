# 0016. Wolverine carries the events between modules, hidden behind the event bus

Status: Accepted

## Decision

The integration events between modules go through **Wolverine 7.1.1** (MIT), inside the API
process, with its outbox and inbox in Postgres (schema `wolverine`, see
[0015](0015-postgres-schema-per-module.md)) and durable local queues. It replaced
`InProcessEventBus`, which published after the save: an event could be lost between the two.

- **Wolverine stays behind the module's own abstractions**, as the reference course hides
  MassTransit. A module publishes through `IEventBus` and handles an event with
  `IIntegrationEventHandler<T>` (`Common.Application`). Only `Common.Infrastructure` knows Wolverine:
  `WolverineEventBus` implements `IEventBus`, and `IntegrationEventMessageHandler<T>` is the only
  handler Wolverine discovers (conventional discovery is off; one closed generic per event some
  module handles), which resolves the module's handlers in a scope of its own. `AddInfrastructure`
  configures it. Changing the mechanism changes those three pieces, not Domain, Application or
  Presentation. The module's commands and queries keep their own handlers and decorators
  ([0014](0014-clean-architecture-layers-with-command-and-query-handlers.md)); Wolverine is not the
  mediator.
- **The handlers of another module's events live in the consuming module's Presentation, in
  `Consumers/`**, apart from the endpoints, so the folder says what comes in from the queue:
  `Notifications.Presentation/Consumers/ReplySentIntegrationEventHandler`,
  `Replies.Presentation/Consumers/EmailDeliveredIntegrationEventHandler` and
  `EmailFailedIntegrationEventHandler`. The architecture tests of each module keep every handler there
  and nothing else in that folder.
  A handler only maps the event to a command; a failed command throws, and Wolverine retries.
- **The repository dispatches the domain events inside the outbox.** `RunRepository` (and
  `DeliveryRepository` in Notifications) opens a scope, enrolls its `DbContext` in Wolverine's
  `IDbContextOutbox`, dispatches the aggregate's domain events in that scope and commits with
  `SaveChangesAndFlushMessagesAsync`. The use cases no longer dispatch events themselves.
- **One hop.** The domain event is translated into the integration event before it enters the
  outbox: `ReplySentDomainEventHandler` publishes `ReplySentIntegrationEvent` through `IEventBus`, and
  `WolverineEventBus` stores it with the run because the scope's outbox has a context enrolled. The
  run and the message commit together, or neither does. The reference course stores the domain
  events in its own `outbox_messages` table and a Quartz job publishes them later (two hops);
  Wolverine's `PublishDomainEventsFromEntityFrameworkCore` was not used for the same reason.
- **The flow of a sent reply:**

  ```
  Replies: Run raises ReplySent ──► ReplySentIntegrationEvent (outbox, with the run)
  Notifications: queue a Delivery (unique run, ticket, text hash) ──► send by SMTP (MailKit)
                 ──► Delivered, or Failed at the third attempt
                 ──► EmailDelivered / EmailFailedIntegrationEvent (outbox, with the delivery)
  Replies: MarkDelivery records the outcome on the run's sent reply (the first report stands)
  ```

  Only email replies are delivered; a chat reply stays `Queued`. `MarkDelivery` waits for the
  run's gate (`ActiveRun.Gate`) while this process still drives the run, so a review that saves
  the run cannot overwrite the report.
- **Retries are generic, in `Common.Infrastructure`**: any handler that throws gets the same event
  again after 0.5 s, 2 s and 5 s (`InfrastructureConfiguration.RetryCooldowns`); after the last pause
  the event goes to the dead letters. A module that counts its attempts decides before that:
  `Delivery` is `Failed` at the third failed send.
- **SMTP asks for TLS (STARTTLS) by default** (`SmtpOptions.Security`). Only Mailpit, the local
  container Aspire starts and passes as the `mailpit` connection string, is reached in plain text.
  The sender is `support@example.com` and the subject `Re: <subject of the email>`.
- Wolverine compiles its handlers at start (`WolverineFx.RuntimeCompilation`) in every environment.
  Without a database (tests, evals) it runs in memory, with no outbox.

## Alternatives discarded and why

- MassTransit. Version 9 needs a commercial license, and the experiment should stay free to run and
  to copy.
- An outbox of our own (table, EF interceptor, Quartz job, inbox table), as in the reference course.
  It is more code to own, and it publishes in two hops.
- Hangfire. It schedules background jobs; it has no inbox, no message routing and no outbox tied to
  the EF Core transaction.
- A workflow engine (Temporal, Durable Task). Each event triggers one short step; there is no long
  process to orchestrate.
- Keeping `InProcessEventBus`. No retries, and an event is lost if the process stops between the
  save and the publish.
- Wolverine as the mediator for commands and queries too. It would replace the decorators and bring
  Wolverine into Application.

## Evidence

`OutboxTests` (Postgres): `A_saved_run_publishes_its_reply_to_the_other_modules`,
`A_run_that_cannot_be_saved_publishes_nothing` (no message and no envelope left). Notifications
integration tests (Postgres, Wolverine and a fake mail server):
`A_sent_reply_is_delivered_by_email_and_announced`, `A_refused_email_is_tried_three_times_then_failed`,
`The_same_reply_delivered_twice_sends_one_email`, `A_reply_on_another_channel_is_not_emailed`.
`DeliveryReportTests`: `A_delivered_email_marks_the_reply_as_delivered`,
`A_failed_email_marks_the_reply_as_failed_with_the_reason`,
`A_report_that_arrives_again_changes_nothing_and_does_not_fail`. `IntegrationEventTests` (in memory).
`SolutionTests.Only_infrastructure_knows_the_message_bus`: Domain, Application, Presentation and
IntegrationEvents never reference Wolverine. What it does not cover is in [limits](../limits.md).
