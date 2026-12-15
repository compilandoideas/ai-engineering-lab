# 0015. One Postgres database, one schema per module

Status: Accepted

## Decision

The app keeps its data in one database, `hitl`, on the Postgres that Aspire starts, and each owner
has a schema of its own. The simulated mailbox is not the app's: the Inbox service keeps it in a
database of its own, `inbox` (schema `mailbox`), on the same server
([0017](0017-inbound-email-by-polling-the-mail-server.md)).

| Schema | Owner | Holds |
|---|---|---|
| `replies` | Replies module | `runs`, `sent_replies`, `approvals`, `rejections`, `audit_entries`, `tickets`, `inbound_emails` |
| `notifications` | Notifications module | `deliveries` |
| `wolverine` | the event bus ([0016](0016-wolverine-for-module-messaging.md)) | outbox, inbox, dead letters |

- **Each owner migrates its own schema** on start and keeps its EF Core migration history in it
  (`<schema>.__EFMigrationsHistory`): the API migrates `replies` and `notifications`; the Inbox
  service migrates `mailbox` in its own database. Each module has its `DbContext` in `Infrastructure/Database`, one
  `IEntityTypeConfiguration<>` per table and snake_case names (`EFCore.NamingConventions`).
  Wolverine creates and updates its own schema at start; it is not part of any EF migration.
- **One short `DbContext` per operation.** The stores open a context from `IDbContextFactory<>`, save
  and close it; there is no `IUnitOfWork`. The agent (Microsoft Agent Framework) may call its tools in
  parallel and a `DbContext` is not thread-safe. The one exception is the save that publishes: a
  repository enrolls its context in Wolverine's outbox so the aggregate and its events commit
  together (see 0016).
- **The tickets are seeded by the migration** (`HasData` from `SampleTickets`), in English and
  Spanish, with the key (language, id), because the ids repeat across languages. The ticket
  repository filters by the run's language (`RunContext`).
- **The scope is the run.** Rows carry `run_id`, and idempotency is (run, ticket, text hash): a unique
  index on `sent_replies` in Replies and on `deliveries` in Notifications. Counting what a ticket
  received across runs is out of scope.
- **The run is the aggregate saved; the agent session is not.** `runs` keeps status, mode, scenario,
  the ticket's language and the subject of the email, and the pending reviews and the sent replies (with their delivery
  status) as `jsonb`. `GET /api/runs/{id}` reads the run from the database, with or without a live
  session; reviewing a run whose session is gone answers 409. The session (MAF) stays in the API's
  memory: on start, runs an earlier process left `Starting` or `AwaitingReview` are closed as
  `Failed` with the reason. One API instance is assumed ([limits](../limits.md)).
- **Without the `hitl` connection string** the modules register in-memory adapters, so unit tests
  and evals run without Docker.

## Alternatives discarded and why

- One database per module. Aspire makes it cheap, but the outbox (0016) must live in the database
  of the transaction it joins: one database per module means one message store per database and a
  bus that spans them. Schemas give each module its own tables and migrations with one connection.
- One shared schema. The migration histories collide and nothing shows which module owns a table.
- Keeping the in-memory stores. A restart lost every run, and there is no outbox without a
  transaction: an event could be published for a change that was never saved.
- A unit of work across the stores of a run. It would share one `DbContext` between tool calls that
  run in parallel.
- Tickets as code only. A table seeded by migration has the shape of a real catalog and lets a
  query filter by language and id like any other data.

## History

Until [0017](0017-inbound-email-by-polling-the-mail-server.md) the Web kept the mailbox as schema
`mailbox` in `hitl`. An existing volume may still hold that schema; it is no longer used and can be
dropped (`DROP SCHEMA mailbox CASCADE` in `hitl`) or the volume removed.

## Evidence

`PostgresStoreTests` (Testcontainers): `A_run_reads_back_as_it_was_saved`,
`The_gateway_sends_a_text_once_per_run_and_runs_do_not_see_each_other`,
`The_migration_seeds_the_tickets_of_both_languages`,
`A_run_finds_tickets_of_its_language_whatever_the_case`,
`On_start_the_runs_an_earlier_process_left_open_are_failed_with_the_reason`. In the Inbox service:
`The_mailbox_lives_in_its_own_schema_with_its_migration_history` and
`A_run_the_api_forgot_keeps_its_status_and_says_why`. `SolutionTests.Only_a_module_infrastructure_knows_the_database`
checks that Domain, Application and Presentation reference neither EF Core nor Npgsql.
