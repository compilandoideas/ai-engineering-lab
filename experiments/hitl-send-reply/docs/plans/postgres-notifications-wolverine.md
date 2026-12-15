# Postgres, módulo Notifications y Wolverine

Persistir el módulo Replies en Postgres (una base `hitl`, un schema por módulo), crear el módulo
Notifications que entrega las respuestas por SMTP a Mailpit, y conectar ambos con Wolverine
(outbox e inbox transaccionales con EF Core y Postgres, colas locales durables). La bandeja muestra
dos estados por respuesta: **en cola** y **entregado** (o fallido). Todo en `experiments/hitl-send-reply`.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

### Decisiones tomadas con el usuario (no reabrir)
- Una base `hitl` en el Postgres de Aspire; schemas `mailbox` (Web), `replies`, `notifications` y el de Wolverine (`wolverine`).
- Módulo nuevo **Notifications**, con las mismas capas que Replies (Domain, Application, Infrastructure, Presentation, IntegrationEvents).
- Mensajería con **Wolverine** (MIT). Reemplaza `InProcessEventBus`. Nada de MassTransit (v9 comercial) ni outbox/Quartz propio.
- Wolverine solo para mensajería entre módulos; los handlers CQRS propios (`ICommandHandler`, decoradores) se quedan.
- Alcance **por run**, como hoy: las filas llevan `run_id`; la idempotencia es (run, ticket, hash del texto). Contar por ticket entre runs queda fuera.
- Tickets en una **tabla sembrada** por migración de EF (`HasData`), clave (idioma, id), porque los ids se repiten en inglés y en español. El repositorio filtra por el idioma de `RunContext`.
- Los runs activos (sesión del agente MAF) siguen en memoria; no se serializan.
- Adapters en memoria se mantienen para tests unitarios y evals (sin Docker).
- Pruebas: integración con Testcontainers (Postgres) y SMTP falso; smoke e2e de Aspire contra la API HTTP de Mailpit.
- Asunto del correo: `Re: <asunto del email original>` (el asunto se guarda en el run).
- Reintentos SMTP: política de Wolverine, 3 intentos con espera creciente; después, `Failed`.
- Remitente: `support@example.com`.
- Fase 2 (decidido 2026-12-15): ports de Replies **async** (estilo Evently); EF con **`IDbContextFactory` por operación** (cada store abre un contexto corto y guarda al instante; el agente MAF puede llamar herramientas en paralelo y un DbContext no es thread-safe), **sin `IUnitOfWork`**; `GET /api/runs/{id}` lee el run **desde la base** aunque la sesión se haya perdido (el run guarda modo y escenario; la auditoría se lee de la base), revisar sin sesión sigue en 409; la pasarela tiene **su tabla `sent_replies`** (índice único run+ticket+hash) y el run guarda su copia de enviados y pendientes en **jsonb**.
- Commits y push solo cuando el usuario lo pida. Records con un parámetro por línea. Comentarios y docs en español neutro/chileno o inglés como el resto del código (el código y los comentarios existentes están en inglés).

## Phase 1: Aspire: base `hitl`, Mailpit y schema `mailbox`
Status: Complete

- [x] `AppHost.cs`: reemplazar `postgres.AddDatabase("mailbox")` por `postgres.AddDatabase("hitl")`; pasar `hitl` a `api` y `web` con `WithReference(...).WaitFor(...)`.
- [x] Agregar Mailpit al AppHost (paquete `CommunityToolkit.Aspire.Hosting.MailPit`, fijado en `Directory.Packages.props`); `api` recibe `WithReference(mailpit).WaitFor(mailpit)`. Endpoint UI externo para abrir la bandeja de Mailpit desde el dashboard.
- [x] Web: `AddNpgsqlDbContext<MailboxDbContext>("hitl")`; `MailboxDbContext.OnModelCreating` con `HasDefaultSchema("mailbox")` y `MigrationsHistoryTable("__EFMigrationsHistory", "mailbox")`.
- [x] Regenerar las migraciones de la Web en una sola inicial (se borraron los archivos y `dotnet ef migrations add InitialMailbox`), porque cambia el schema. Los datos de desarrollo se recrean (borrar el volumen `hitl-send-reply-postgres` está documentado en README).
- [x] Ajustar `HitlSendReply.Web.IntegrationTests` (Testcontainers) al nuevo schema.
- [x] README y `docs/guides/run.md`: Mailpit en la línea de arranque, nota del volumen viejo (`docker volume rm hitl-send-reply-postgres`).

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test tests/HitlSendReply.Web.IntegrationTests` → todo verde.
- `aspire run` (o `dotnet run --project HitlSendReply.AppHost`) en background; `curl -s localhost:<web>/health` → 200; `psql` / `docker exec` contra el contenedor: `\dn` en `hitl` muestra `mailbox`. `curl -s localhost:<mailpit-ui>/api/v1/messages` → JSON con `total`.
- `node tests/e2e/smoke.mjs` → `smoke: OK`. Restaurar `docs/images` con `git checkout -- docs/images`.

### Phase Summary
- `CommunityToolkit.Aspire.Hosting.MailPit` 13.6.1 (depende de Aspire.Hosting 13.6.4; la 17.0.0 es para Aspire 17). `AddMailPit("mailpit")`; la API ya recibe `hitl` y `mailpit` aunque todavía no los usa (Fases 2 y 4).
- Web: `AddNpgsqlDbContext<MailboxDbContext>("hitl", configureDbContextOptions: o => o.UseNpgsql(n => n.MigrationsHistoryTable(HistoryRepository.DefaultTableName, MailboxDbContext.Schema)))`; `MailboxDbContext.Schema = "mailbox"` + `HasDefaultSchema`. Migración única `InitialMailbox`. Para correr `dotnet ef` en la Web sin Aspire: `ConnectionStrings__hitl="Host=localhost;Database=hitl;Username=x;Password=x" AgentApi__BaseUrl=http://localhost dotnet ef migrations add <Name> --project src/frontend/web/HitlSendReply.Web --output-dir Mailbox/Migrations`.
- Test nuevo `The_mailbox_lives_in_its_own_schema_with_its_migration_history` (Testcontainers).
- Verificado 2026-12-15: build 0/0; suites 10, 15, 60, 84, 22, Evals 12+2 skip. Aspire arriba: `/health` 200 en API y Web; `\dn` en `hitl` muestra `mailbox` con `__EFMigrationsHistory`, `inbound_emails`, `email_replies`; Mailpit `GET /api/v1/messages` → `total: 0`; `node tests/e2e/smoke.mjs` → `smoke: OK` (capturas restauradas).
- Ojo: en esta máquina hay otros contenedores postgres/mailpit de otros proyectos; el nuestro es el que monta el volumen `hitl-send-reply-postgres` (`docker ps -q --filter volume=hitl-send-reply-postgres`). El password está en `POSTGRES_PASSWORD` del contenedor.

## Phase 2: Replies persistido en Postgres (EF Core)
Status: Complete

- [x] Paquetes en Replies.Infrastructure: `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions` (snake_case), `Microsoft.EntityFrameworkCore.Design` en el proyecto de arranque de migraciones.
- [x] `Infrastructure/Database/RepliesDbContext` con `HasDefaultSchema("replies")`, historial de migraciones en `replies`, y `IEntityTypeConfiguration<>` por tabla en `Infrastructure/Database/Configurations/` (estilo Evently).
- [x] Tablas: `runs` (agregado `Run`, con asunto del email), `sent_replies` (único `run_id, ticket_id, text_hash`), `approvals` (ledger), `review_history`, `audit_entries`, `tickets` + `orders` (clave `language, id`), `inbound_emails` (log de idempotencia del email entrante).
- [x] Siembra de tickets con `HasData` desde `SampleTickets` (inglés y español) en la migración inicial `InitialReplies`.
- [x] Repositorios EF en las carpetas existentes (`Infrastructure/Repositories`, `Approval`, `Audit`, `Gateway`, `Runs`): `EfRunRepository`, `EfTicketRepository`, `EfReviewHistory`, `EfApprovalLedger`, `EfAuditLog`, `EfReplyGateway`, `EfInboundEmailLog`. Todos filtran por `RunContext.RunId` donde corresponda.
- [x] `RunContext` gana `RunId`; `Pipeline.Create` lo fija al abrir el scope.
- [x] Ports async (antes de EF, todo aún en memoria): `IRunRepository` (`FindAsync`, `AddAsync`, `UpdateAsync`), `ITicketRepository.FindAsync`, `ITicketDirectory.ForAsync`, `IApprovalLedger`, `IReviewHistory`, `IReplyGateway`, `IAuditLog`, `IInboundEmailLog`; `PublishPolicy` y handlers ajustados; suites verdes.
- [x] Cada store EF usa `IDbContextFactory<RepliesDbContext>` y guarda en la misma operación (sin `IUnitOfWork`); `EfReplyGateway.TrySendAsync` se apoya en el índice único para no duplicar.
- [x] `Run` guarda `Mode` y `Scenario`; `PendingReviews` y `Sent` del run en jsonb. `GetRun` arma el DTO desde el run y la auditoría guardada, con o sin sesión activa.
- [x] `DependencyInjection.AddRepliesModule(configuration)`: con connection string `hitl` registra los adapters EF; sin ella, los en memoria (tests unitarios y evals siguen sin Docker). Migración aplicada al arrancar la API (igual que la Web).
- [x] `IActiveRuns` sigue en memoria (sesión MAF).
- [x] Prueba de arquitectura: Application y Domain no referencian `Microsoft.EntityFrameworkCore`.

- [x] **Bug del smoke tras reinicio (arreglado)**: con el log de emails entrantes ahora persistido, al reiniciar la Web re-envía los emails demo con los **mismos EmailId** y la API los trata como `Duplicate` del run viejo (que `PrepareRepliesDatabaseAsync` dejó `Failed`), así que la fila "Package arrived damaged" no vuelve a Review y `node tests/e2e/smoke.mjs` falla esperando `[data-testid="mail-row"][data-subject="Package arrived damaged"]`. Arreglo sugerido: que `DemoMailboxSeeder` (Web) use un EmailId nuevo por arranque para los demo (o que la API no cuente como duplicado un email cuyo run quedó interrumpido). Verificar con smoke tras reinicio. **Hecho:** `DemoMailboxSeeder` borra los demos anteriores por remitente+asunto y los vuelve a crear con ids nuevos en cada arranque (`DemoEmail` ya no lleva `Id`).
- [x] **Refactor (hecho):** `Publishing/CheckEdit` no es una query (no es lectura para Presentation; recibe y devuelve valores de dominio para `SupportRunner`): es validación del comando. Fusionarla en `ApplyVerdictCommandHandler` (falla con `RunErrors.EditRefused`, edición sin cambios = aprobación); `SupportRunner.ResumeAsync` llama al comando **antes** de `TryTakeAwaiting` para que una edición rechazada deje la revisión pendiente; borrar `CheckEditQuery`, su handler y el registro en `Pipeline.cs`. Renombrar `AgentAnswer` a `ApplyVerdictResponse` (sufijo de Evently; se queda en Application, no es contract).
- [x] **Limpieza de eventos de dominio (decisión 2026-12-15, hecha):** borrar `ReplyApprovedDomainEvent` y `ReplyRejectedDomainEvent` (Domain/Runs) y su `RaiseDomainEvent` en `Run` (líneas ~99 y ~103): no tienen handler (los de solo log se borraron), son código muerto. Ajustar `DomainEventRegistrationTests` y cualquier test que los espere. Se queda `ReplySentDomainEvent` + `ReplySentDomainEventHandler`: su único uso es traducir a `ReplySentIntegrationEvent` para Notifications (patrón de Evently `TicketTypePriceChangedDomainEventHandler`). Si después algo dentro de Replies debe reaccionar a una aprobación o un rechazo (p. ej. escribir la auditoría desde handlers en vez de llamar `IAuditLog` en los comandos), se vuelven a agregar junto con su handler.
- [x] Docs de la fase (ADR 0015 se escribe en Fase 6; ya actualizados limits.md, overview.md, maf-mapping.md y comentarios de la Web).

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0/0.
- `dotnet test` en UnitTests, Evals, ArchitectureTests → mismos conteos que antes (60, 12+2 skip, 14+, 10) más los nuevos.
- Tests de integración nuevos con Testcontainers (`tests/HitlSendReply.Modules.Replies.IntegrationTests/Database/`): crear run, enviar respuesta, reabrir con otro `DbContext` y leer el run y `sent_replies`; segundo `TrySend` igual devuelve `false`; tickets sembrados en ambos idiomas.
- IntegrationTests existentes (84) siguen verdes, en memoria.
- Smoke de Aspire → `smoke: OK`; tras reiniciar la API, `GET /api/runs/{id}` de un run terminado sigue respondiendo.

### Phase Summary
_(cerrada 2026-12-15)_
- Commit `e96881d`: ports async (en memoria). El resto de la fase va en el commit siguiente.
- Dominio estilo Evently `Attendee`: `Run`, `Ticket`, `Order` con ctor privado vacío y `private set`; `Run.Start(id, ticketId, message, RunMode mode, int? scenario)`; `RunMode` pasó de Application (`RunSessionMode`) a `Domain/Runs/RunMode.cs`.
- `RunSession` lleva `RunId` (de `RunContext.RunId`, fijado al abrir el scope en `Pipeline.Create`); `ReceiveInboundEmail` usa `session.RunId`.
- Nuevo port `Application/Abstractions/Audit/IAuditTrail` (auditoría de un run fuera de su scope); `GetRun` lee el run de la base y la auditoría de la sesión activa o del trail. `RunDtoMappings.ToDto(run, audit)`.
- Infrastructure: `Database/RepliesDbContext` (schema `replies`, snake_case con EFCore.NamingConventions, historial en `replies`), `Database/Rows.cs` (filas de registros), `Database/Configurations/*` (Run con `PendingReviews`/`Sent` en jsonb vía records JSON privados; Ticket clave (language,id) con Order owned y `HasData` desde `SampleTickets`), `Database/RepliesDbContextFactory` (design-time), migración `Database/Migrations/*_InitialReplies`.
- Stores EF (sin prefijo; los en memoria conservan `InMemory*`): `Repositories/RunRepository, TicketRepository, TicketDirectory, ReviewHistory`, `Approval/ApprovalLedger`, `Gateway/ReplyGateway` (unique violation = ya enviado), `Audit/AuditLog, AuditTrail, InMemoryAuditTrail`, `Runs/InboundEmailLog` (reclama el EmailId con insert antes de registrar).
- `DependencyInjection.AddRepliesModule(services, configuration)`: con `ConnectionStrings:hitl` registra EF (factory + stores) y `AddRunScope` usa `TryAdd` para que los en memoria solo entren sin base. `PrepareRepliesDatabaseAsync()` migra y marca `Failed` (`InterruptedReason`) los runs `Starting/AwaitingReview` que dejó un proceso anterior (se asume una sola instancia de API). `Program.cs` de la API lo llama al arrancar.
- Paquetes fijados: `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3, `EFCore.NamingConventions` 10.0.1, `Microsoft.EntityFrameworkCore.Relational` 10.0.14 (referencia explícita para alinear con Design 10.0.14 y evitar MSB3277).
- Generar migraciones: `dotnet ef migrations add <Name> --project src/backend/modules/Replies/HitlSendReply.Modules.Replies.Infrastructure --startup-project src/backend/modules/Replies/HitlSendReply.Modules.Replies.Infrastructure --output-dir Database/Migrations`.
- Tests: `tests/HitlSendReply.Modules.Replies.IntegrationTests/Database/` (RepliesDatabase fixture Testcontainers + 8 `PostgresStoreTests`), `Support/DockerFactAttribute.cs`; `SolutionTests` separa "nadie conoce Web/MudBlazor" de "solo Infrastructure conoce EF/Npgsql"; `InactiveRunTests` ahora: run sin sesión se lee (200) pero no se revisa (409).
- Verificado: build 0/0; suites 11, 15, 60, 92 (incluye 8 de Postgres reales), 22, Evals 12+2 skip. Aspire: tablas `replies.*` con filas tras el smoke; tras reiniciar, `GET /api/runs/{id}` de un run completado devuelve status, modo, escenario, enviados y auditoría; revisar un run huérfano → 409. Smoke tras reinicio arreglado (ver abajo).
- Cierre de la fase:
  - Smoke tras reinicio: `DemoMailboxSeeder` recrea los demos con ids nuevos por arranque (la API es idempotente por EmailId y los ids fijos volvían como `Duplicate` del run interrumpido). Los demos anteriores se reconocen por remitente+asunto.
  - `CheckEditQuery` borrada: su validación vive en `ApplyVerdictCommandHandler` (edición sin cambios = aprobación; edición que rompe una regla → `RunErrors.EditRefused` antes de registrar nada). `SupportRunner.ResumeAsync` despacha el comando antes de `TryTakeAwaiting`, así la revisión queda pendiente si se rechaza la edición (`ActiveRun.Gate` serializa las revisiones de un run). `AgentAnswer` → `ApplyVerdictResponse`. Test nuevo `An_edit_that_changes_nothing_counts_as_an_approval`.
  - Borrados `ReplyApprovedDomainEvent`, `ReplyRejectedDomainEvent` y `Run.RecordVerdict` (solo levantaba esos eventos); se fueron 2 tests de `RunTests`; `DomainEventRegistrationTests` ahora despacha un `ReplySent`. ADR 0014, overview, maf-mapping y README sin `CheckEdit` ni esos eventos.
  - Verificado: build 0/0; suites 11, 15, 58 (60 − 2 borrados), 93 (92 + 1), 22, Evals 12+2 skip. Aspire: `smoke: OK` en el primer arranque y **tras reiniciar el AppHost**; `GET /api/runs/{id}` de runs previos al reinicio responde (uno `Completed` con enviados, uno interrumpido como `Failed` con su error). Capturas restauradas. El primer smoke falló una vez en "the composer should show the ticket's address" y no se repitió (el mismo chequeo a mano y los dos smokes siguientes pasaron): posible carrera de la UI, vigilar.
  - Ojo al parar el AppHost en background: quedan procesos `HitlSendReply.Api`/`Web` huérfanos; matarlos con `pkill -f "experiments/hitl-send-reply/src/frontend"` antes de volver a arrancar.

## Phase 3: Wolverine como bus entre módulos (outbox en Replies)
Status: Complete

- [x] Paquetes `WolverineFx`, `WolverineFx.EntityFrameworkCore`, `WolverineFx.Postgresql` (fijar versión estable más reciente compatible con .NET 10).
- [x] API `Program.cs` (hecho vía `AddInfrastructure` en Common.Infrastructure, ver resumen): `UseWolverine(opts => …)` con `PersistMessagesWithPostgresql(hitl, "wolverine")`, `UseEntityFrameworkCoreTransactions()`, `Policies.UseDurableLocalQueues()`, `Policies.AutoApplyTransactions()`; Wolverine descubre solo los adaptadores de Infrastructure (ver abajo), nunca los handlers de Presentation.
- [x] Borrar `InProcessEventBus`; `IEventBus` se implementa con `IDbContextOutbox`/`IMessageBus` de Wolverine en `Common.Infrastructure/EventBus/WolverineEventBus`, de modo que publicar ocurre en la misma transacción que el `SaveChanges` del módulo.
- [x] `ReplySentIntegrationEvent` (en `Replies.IntegrationEvents`) lleva: `RunId`, `TicketId`, `TextHash`, `Recipient`, `Channel`, `Subject`, `Text`, `OccurredAt`. Un parámetro por línea.
- [x] `ReplySentDomainEventHandler` publica por el outbox; ya no hay ventana de pérdida entre guardar y publicar.
- [x] **Wolverine oculto tras abstracciones propias (decisión 2026-12-15)**, para poder cambiar de mecanismo después (como Evently oculta MassTransit):
  - Publicar: Application solo ve `IEventBus` (ya existe en `Common.Application/EventBus`). `WolverineEventBus` en `Common.Infrastructure` lo implementa.
  - Consumir: los handlers de los módulos implementan `IIntegrationEventHandler<T>` / `IntegrationEventHandler<T>` (ya existen) y viven en Presentation sin referenciar Wolverine. Un adaptador genérico en Infrastructure (símil de `IntegrationEventConsumer<T>` de Evently, `Attendance.Infrastructure/Inbox/`), p. ej. `IntegrationEventMessageHandler<T>`, es lo único que Wolverine descubre; resuelve y llama a los `IIntegrationEventHandler<T>`. Verificar que Wolverine acepte tipos genéricos cerrados (`opts.Discovery.IncludeType(typeof(Adapter<ReplySentIntegrationEvent>))`); si no, un adaptador concreto por evento, generado en el registro del módulo.
  - Transacción: `IDbContextOutbox<RepliesDbContext>` scoped por run, usado solo dentro de Infrastructure (el repositorio del run y `WolverineEventBus` comparten la misma instancia); Application sigue viendo `IRunRepository` + `IEventBus`.
  - Cambiar de mecanismo = reemplazar `WolverineEventBus`, el adaptador y la configuración del host; Domain, Application y Presentation no cambian.
- [x] Prueba de arquitectura: solo `Common.Infrastructure`, los `*.Infrastructure` de módulo y el host de la API referencian `Wolverine`; Domain, Application, Presentation e IntegrationEvents no.
- [x] **Decisión (2026-12-15): un solo salto, como traductor en proceso.** `ReplySentDomainEvent` (Domain) lo consume `ReplySentDomainEventHandler` (Application, dentro de Replies, misma transacción) y lo traduce a `ReplySentIntegrationEvent`; lo que entra al outbox de Wolverine es el **evento de integración**. Distinto de Evently, donde `InsertOutboxMessagesInterceptor` guarda los **eventos de dominio** en `outbox_messages` y `ProcessOutboxJob` (Quartz) corre luego los handlers que publican por MassTransit (dos saltos). No usar `PublishDomainEventsFromEntityFrameworkCore`: duplica piezas sin ganancia aquí.
- [x] **Transacción compartida en el camino que envía.** Hoy cada store EF abre su propio `DbContext` (`IDbContextFactory`), sin transacción común. Para que el outbox sea transaccional, el `UpdateAsync` del `Run` que levanta `ReplySent` y la escritura del mensaje deben usar el **mismo** contexto: `IDbContextOutbox<RepliesDbContext>` (o `IDbContextOutbox` + `SaveChangesAndFlushMessagesAsync`). Revisar también `ReplyGateway.TrySendAsync` (fila `sent_replies`) en esa misma transacción. Los demás stores pueden seguir con contexto propio.

### Verification Plan
- `dotnet build` → 0/0; todas las suites anteriores verdes.
- Test de integración (Testcontainers): enviar respuesta y comprobar fila en `wolverine.wolverine_outgoing_envelopes` o el mensaje recibido por un handler de prueba; si `SaveChanges` falla, no queda mensaje publicado.

### Phase Summary
_(cerrada 2026-12-15; sin commitear: el usuario no pidió commit)_
- **Wolverine 7.1.1** (`WolverineFx`, `.EntityFrameworkCore`, `.Postgresql`, `.RuntimeCompilation`). Wolverine 7 ya no compila handlers en runtime por defecto (Production exige código pregenerado; Development exige `WolverineFx.RuntimeCompilation`): se usa `UseRuntimeCompilation()` + `TypeLoadMode.Dynamic` en todos los ambientes (anotado en `docs/limits.md`).
- La configuración de Wolverine vive en `Common.Infrastructure/InfrastructureConfiguration.AddInfrastructure(services, consumerAssemblies, databaseConnectionString)` con `services.AddWolverine(ExtensionDiscovery.ManualOnly, …)`; `Program.cs` de la API solo pasa la connection string `hitl`. Con base: `PersistMessagesWithPostgresql(cs, "wolverine")`, `UseEntityFrameworkCoreTransactions()`, `AutoApplyTransactions()`, `UseDurableLocalQueues()`, `AutoBuildMessageStorageOnStartup = CreateOrUpdate` (Wolverine crea su schema al arrancar; no entra en las migraciones de EF, no se usa `MapWolverineEnvelopeStorage`). Sin base (tests, evals): Wolverine en memoria.
- `DisableConventionalDiscovery()`; por cada `T` con algún `IIntegrationEventHandler<T>` en los ensamblados consumidores se incluye `IntegrationEventMessageHandler<T>` (genérico cerrado: funciona). El adaptador recibe `IServiceScopeFactory` y resuelve los handlers en su scope: Wolverine rechaza inyectar `IServiceProvider` y no puede construir inline handlers `internal` (service location). Los tipos que Wolverine genera deben estar en un namespace (prototipo).
- `WolverineEventBus` (scoped): si el `IDbContextOutbox` del scope tiene un `DbContext` enrolado, publica por el outbox; si no, por `IMessageBus`.
- **Quién despacha los eventos de dominio:** ahora el repositorio, no el caso de uso. `RunRepository.AddAsync/UpdateAsync` abre un scope, enrola su `DbContext` en `IDbContextOutbox`, despacha los eventos del run en ese scope (`DomainEventDispatcher` pasó a scoped y usa el `IServiceProvider` del scope) y guarda con `SaveChangesAndFlushMessagesAsync`. `ReviewRun` y `ReceiveInboundEmail` ya no inyectan `IDomainEventDispatcher`. `InMemoryRunRepository(IServiceScopeFactory? scopes = null)` despacha igual (sin contenedor, los eventos quedan en el run). Borrado el fake `RecordingDispatcher`.
- `Run` guarda `Subject` (migración `AddRunSubject`, `varchar(500)`; validador de `ReceiveInboundEmail` limita el asunto a 500) y expone `ReplySubject` (`Re: <asunto>` o `Re: ticket <id>`). `ReplySentDomainEvent` y `ReplySentIntegrationEvent` llevan además `Subject` y `Text` (la fecha es `OccurredOnUtc` de la base).
- `sent_replies` (pasarela) **no** entra en la transacción del run: se escribe en la llamada de la herramienta y el evento sale al guardar el run al final del turno. Hueco documentado en `docs/limits.md`.
- Tests: `IntegrationEventTests` con host en memoria; `Database/OutboxTests` (2, Postgres): el evento llega al guardar y un run que no se puede guardar (PK duplicada) no publica nada ni deja sobres; `RepliesDatabase` levanta un host como la API (Application + Infrastructure + Replies) sobre el contenedor; handler de prueba en `Support/ReceivedReplies.cs`; `SolutionTests.Only_infrastructure_knows_the_message_bus`.
- Verificado: build 0/0; suites 12, 15, 58, 95 (93 + 2 de outbox), 22, Evals 12+2 skip. Aspire: schemas `mailbox`, `replies`, `wolverine`; `replies.runs.subject` con el asunto; `smoke: OK` dos veces tras reinicio (sin consumidor todavía no hay sobres en `wolverine.*`: llega con Notifications). Capturas restauradas.
- Smoke intermitente: una vez falló "the composer should show the ticket's address" (como en la fase 2), justo después de reiniciar con procesos viejos aún vivos; no se reprodujo con un reinicio limpio. El smoke ahora imprime el valor real si vuelve a fallar.

## Phase 4: Módulo Notifications (entrega SMTP a Mailpit)
Status: Complete

- [x] Proyectos `src/backend/modules/Notifications/HitlSendReply.Modules.Notifications.{Domain,Application,Infrastructure,Presentation,IntegrationEvents}` agregados a `HitlSendReply.slnx`, con `AssemblyReference` en cada capa como Replies.
- [x] Domain: agregado `Delivery` (`DeliveryId`, `RunId`, `TicketId`, `TextHash`, `Recipient`, `Subject`, `Body`, `Status` = `Queued | Delivered | Failed`, `Attempts`, `LastError`, `DeliveredAt`), eventos de dominio `DeliveryDelivered`/`DeliveryFailed`, `DeliveryErrors`; `Domain/Abstractions/Repositories/IDeliveryRepository`, `Domain/Abstractions/Gateway/IEmailSender`.
- [x] Application: `Deliveries/QueueDelivery/` (command, idempotente por run+ticket+hash), `Deliveries/SendDelivery/` (command que llama `IEmailSender` y marca estado), handlers de eventos de dominio que publican `EmailDeliveredIntegrationEvent` / `EmailFailedIntegrationEvent`.
- [x] Infrastructure: `NotificationsDbContext` schema `notifications`, tabla `deliveries` (único `run_id, ticket_id, text_hash`), migración `InitialNotifications`; `Gateway/SmtpEmailSender` con MailKit (paquete `MailKit`) contra la connection string `mailpit`; `SmtpOptions` (Options pattern, remitente `support@example.com`); `DependencyInjection.AddNotificationsModule`.
- [x] Presentation: `IntegrationEvents/ReplySentIntegrationEventHandler` (Wolverine, inbox durable) que despacha `QueueDelivery` y luego `SendDelivery` por cola local durable; reintentos 3 con backoff (`OnException<SmtpException>().RetryWithCooldown(...)`), al agotar marca `Failed`. _Hecho distinto: ver desvíos en el resumen._
- [x] Endpoint opcional `GET api/deliveries?runId=` solo si la UI lo necesita (decidir en Fase 5; por defecto no). _No se agregó._
- [x] Pruebas de arquitectura de Notifications (mismas reglas que Replies: capas, carpetas, endpoints internal sealed) y en `HitlSendReply.ArchitectureTests`: Notifications no referencia proyectos de Replies salvo `Replies.IntegrationEvents`, y viceversa.

### Verification Plan
- `dotnet build` → 0/0; suites verdes.
- Unit tests de `Delivery` (transiciones de estado, idempotencia).
- Integración (Testcontainers Postgres + SMTP falso en memoria): publicar `ReplySentIntegrationEvent` → fila `deliveries` en `Delivered`; con SMTP que falla siempre → `Failed` tras 3 intentos; publicar el mismo evento dos veces → una sola fila y un solo correo.
- Aspire: tras aprobar T-1001 en la bandeja, `curl -s localhost:<mailpit-ui>/api/v1/messages` muestra un mensaje a `ana.perez@example.com` con asunto `Re: …`.

### Phase Summary
_(cerrada 2026-12-15)_
- Módulo `src/backend/modules/Notifications/HitlSendReply.Modules.Notifications.{Domain,Application,Infrastructure,Presentation,IntegrationEvents}` en `HitlSendReply.slnx`, más `tests/HitlSendReply.Modules.Notifications.{UnitTests,IntegrationTests,ArchitectureTests}`.
- Domain: `Deliveries/Delivery` (`AggregateRoot<Guid>`, `Queue`, `MarkDelivered`, `RecordFailure`, `MaxAttempts = 3`; los intentos los cuenta el agregado: dos fallos lo dejan `Queued`, el tercero `Failed`), `DeliveryStatus`, `DeliveryErrors`, `DeliveryDelivered/DeliveryFailedDomainEvent`; puertos `Abstractions/Repositories/IDeliveryRepository` (`FindByReplyAsync` por run+ticket+hash) y `Abstractions/Gateway/IEmailSender` (devuelve `Result`, no lanza).
- Application: `Deliveries/QueueDelivery` (idempotente: devuelve el id existente), `Deliveries/SendDelivery` (una entrega ya decidida no se reenvía; un intento fallido que deja la entrega `Queued` devuelve `Deliveries.NotSent`), y en `SendDelivery/` los handlers de dominio que publican `EmailDeliveredIntegrationEvent` / `EmailFailedIntegrationEvent` (en `Notifications.IntegrationEvents`, sin consumidor hasta la fase 5). `TimeProvider` inyectado.
- Infrastructure: `NotificationsDbContext` (schema `notifications`, tabla `deliveries`, índice único `run_id, ticket_id, text_hash`), migración `InitialNotifications`; `DeliveryRepository` igual que `RunRepository` (scope + `IDbContextOutbox` + despacho + `SaveChangesAndFlushMessagesAsync`) e `InMemoryDeliveryRepository`; `Gateway/SmtpEmailSender` (MailKit, una conexión por correo, sin TLS), `SmtpOptions` (sección `Smtp`, host/puerto desde la connection string `mailpit` = `Endpoint=smtp://host:port`, remitente `support@example.com`), `InMemoryEmailSender` sin servidor de correo. `AddNotificationsModule` / `PrepareNotificationsDatabaseAsync`.
- MailKit 4.18.1; MimeKit arrastra `System.Security.Cryptography.Pkcs` 10.0.0 con vulnerabilidades (NU1902/NU1903 como error): fijado 10.0.16 en `Directory.Packages.props` y referenciado en Notifications.Infrastructure.
- **Desvíos del plan:** (1) el handler vive en `Presentation/Deliveries/ReplySentIntegrationEventHandler` (carpeta del agregado, como Evently), no en `Presentation/IntegrationEvents`; (2) no hay un mensaje `SendDelivery` aparte en cola local: el mismo handler encola (guarda `Queued`) y luego envía; si el intento falla lanza `HitlSendReplyException` y Wolverine reintenta el evento completo (encolar encuentra la misma entrega); (3) reintentos genéricos en `Common.Infrastructure`: `OnAnyException().RetryWithCooldown(500 ms, 2 s, 5 s)` (`InfrastructureConfiguration.RetryCooldowns`), no `OnException<SmtpException>`; el agregado decide `Failed` al tercer intento, antes de agotar las pausas; después de la última, dead letters. Solo se envían respuestas con `Channel == "Email"`.
- API: `AddApplication` y `AddInfrastructure` con los ensamblados de Notifications; `AddNotificationsModule`; migra `notifications` al arrancar. La AppHost ya pasaba `mailpit` a la API (fase 1).
- Tests: unitarios 9 (agregado + casos de uso con el store en memoria); integración 4 (Postgres + Wolverine + `FakeMailServer`: entregado y anunciado; `bounce*` → 3 intentos y `Failed` + `EmailFailed`; el mismo evento dos veces → una fila y un correo; canal Chat → nada); arquitectura 12 (capas, carpetas, handlers internal sealed, MailKit solo en Gateway); `SolutionTests.Modules` incluye Notifications.
- Revisión de seguridad (después del commit de la fase): `SmtpOptions.Security` exige STARTTLS por defecto; solo la connection string de Aspire (`mailpit`) usa texto plano. Los fallos SMTP se describen con código y tipo (`SMTP 550 MailboxUnavailable (...)`), nunca con el texto del servidor, en `LastError`, logs y `EmailFailed`. Sin credenciales SMTP todavía (Mailpit no las pide).
- `docs/limits.md`: Mailpit recibe los correos; un correo puede salir dos veces (caída entre SMTP y guardar, o el mismo evento en paralelo); tres intentos y dead letters.
- Smoke: el chequeo "composer should show the ticket's address" era una carrera del smoke (leía el composer del correo abierto antes, `valentina.soto@example.com`); ahora espera el texto esperado. `smoke: OK` en el primer arranque y tras dos reinicios.
- Verificado: build 0/0; Replies arquitectura 15, unitarios 58, integración 95, Web 22, Evals 12+2 skip; solución 12; Notifications 9, 12, 4. Aspire: schemas `mailbox`, `replies`, `notifications`, `wolverine`; Mailpit con los correos de los demos (ana.perez "Re: Where is my order?", lucia.fernandez) y los del smoke (li.wang aprobado y editado), remitente `support@example.com`; `notifications.deliveries` todas `Delivered` con 1 intento; `wolverine_incoming_envelopes` con los `ReplySent` en `Handled`; dead letters 0. Capturas restauradas.

## Phase 5: Estado de entrega de vuelta en Replies y en la bandeja
Status: Complete

- [x] `Run`/`SentReply` gana `DeliveryStatus` (`Queued | Delivered | Failed`), `Queued` al enviar.
- [x] Replies.Presentation: `EmailDeliveredIntegrationEventHandler` y `EmailFailedIntegrationEventHandler` (inbox durable) que despachan un command `Runs/MarkDelivery/` en Application. _En `Presentation/Runs/`, no `IntegrationEvents/`: ver resumen._
- [x] `SentReplyDto` en Contracts gana `DeliveryStatus` (string); `RunMapper` lo mapea.
- [x] Web/Blazor: chip "En cola" / "Entregado" / "Fallido" en la respuesta enviada; la bandeja refresca el run (polling existente o al abrir).
- [x] Ajustar el smoke `tests/e2e/smoke.mjs`: esperar "Entregado" y verificar el correo en la API de Mailpit (destinatario y asunto).

### Verification Plan
- `dotnet build` → 0/0; todas las suites verdes.
- Integración: evento `EmailDelivered` cambia `sent_replies.delivery_status` a `Delivered`; evento repetido no falla (idempotente). _El estado vive en `replies.runs.sent` (jsonb), no en `sent_replies`: ver resumen._
- `node tests/e2e/smoke.mjs` con Aspire arriba → `smoke: OK`, captura muestra "Entregado"; restaurar `docs/images` si no se quiere actualizar capturas.

### Phase Summary
_(cerrada 2026-12-15)_
- Domain: `Runs/DeliveryStatus` (`Queued | Delivered | Failed`); `SentReply` gana `Delivery` y `DeliveryError`, `Create` lo deja `Queued`, `Restore` (desde la base), `Delivered()` / `Failed(error)` devuelven una copia. `Run.RecordDelivery(ticketId, textHash, delivered, error)`: idempotente, **el primer resultado se queda** (un reporte repetido o tardío no cambia nada); respuesta desconocida → `RunErrors.ReplyNotSent`. `Run.Advance` conserva el estado ya reportado de las respuestas conocidas (la pasarela las lista todas como recién enviadas).
- **Dónde vive el estado (desvío del Verification Plan):** en la copia del run (`replies.runs.sent`, jsonb, campos `Delivery` y `DeliveryError`), no en una columna `sent_replies.delivery_status`: el DTO se arma desde el run y el comando trabaja sobre el agregado. Sin migración: el jsonb sin `Delivery` (runs viejos) se lee como `Queued`.
- Application: `Runs/MarkDelivery/MarkDeliveryCommand(+Handler)`. **Concurrencia:** si el run está activo en este proceso, el handler espera `ActiveRun.Gate` antes de leer y guardar; así una revisión (que lee el run bajo el gate, corre el agente y guarda) no pisa el reporte. Sin guardia entre instancias de API (anotado en `docs/limits.md`).
- Presentation: `Runs/EmailDeliveredIntegrationEventHandler` y `Runs/EmailFailedIntegrationEventHandler` (carpeta del agregado, como Notifications en la fase 4); fallo del comando → `HitlSendReplyException` → reintentos de Wolverine. Replies.Presentation referencia `Notifications.IntegrationEvents` (la regla de `SolutionTests` ya lo permitía). La API ya pasaba `Replies.Presentation` como ensamblado consumidor.
- Contracts: `SentReplyDto` gana `DeliveryStatus` (string) y `DeliveryError` (string?). `RunDtoMappings` los mapea (el plan decía `RunMapper`).
- Web: `Components/DeliveryChip.razor` (estilo `mail-badge`, `data-testid="delivery-status"`, `data-status`, motivo en `title`), solo para respuestas `Email` (chat no tiene módulo de entrega: queda `Queued`). `MailReply.razor` sigue leyendo el run mientras haya un correo `Queued` (1 s, hasta 60), al abrir y después de revisar. Etiquetas `DeliveryQueued/Delivered/Failed` (EN "Queued/Delivered/Failed", ES "En cola/Entregado/Fallido").
- Smoke: tras aprobar, reabre la fila (al aprobar sale de "To review" y se cierra), espera `Delivered`, cambia a ES y espera "Entregado"; con `MAILPIT_URL` (o 2.º argumento) busca en `/api/v1/search` el correo `Re: <asunto>` y verifica destinatario `li.wang@example.com` y remitente `support@example.com`. La captura `inbox-sent` espera el chip `Delivered`. `openRow` busca los correos demo por el buscador cuando quedan fuera de la primera página (la base acumula correos de smokes anteriores; con ~55 la fila demo ya no aparecía). `docs/guides/run.md` explica `MAILPIT_URL`.
- Tests nuevos: unitarios 5 (`RunTests`: en cola hasta el reporte, fallo con motivo, primer reporte gana, reporte desconocido, `Advance` conserva el estado); integración 4 (`Api/RunsApiTests` aprobación → `Delivered` en memoria de punta a punta; `Database/DeliveryReportTests` en Postgres: entregado, fallido con motivo, reporte repetido/contradictorio sin cambios ni dead letters); arquitectura 2 (handlers de integración internal sealed y en carpeta de agregado de Application). `RepliesDatabase` incluye `Replies.Presentation` como consumidor.
- Verificado: build 0/0; Replies arquitectura 17, unitarios 63, integración 99, Web 22, Evals 12+2 skip; solución 12; Notifications 11, 12, 4. Aspire: `replies.runs.sent` con `"Delivery": "Delivered"`, `wolverine_incoming_envelopes` con `EmailDeliveredIntegrationEvent` en `Handled`; Mailpit con `Re: Damaged package …` de `support@example.com` a `li.wang@example.com`; `MAILPIT_URL=… node tests/e2e/smoke.mjs` → `smoke: OK` tres veces, las dos últimas ya con `openRow` (captura `inbox-sent` con el chip "Delivered"). Capturas restauradas; AppHost detenido y huérfanos muertos (hizo falta `pkill -9`: con SIGTERM seguían vivos).

## Phase 6: Documentación
Status: Complete

- [x] ADR nueva `docs/adr/0015-postgres-schema-per-module.md` (una base, schemas, migraciones por módulo, tickets sembrados, alcance por run).
- [x] ADR nueva `docs/adr/0016-wolverine-for-module-messaging.md` (por qué Wolverine y no MassTransit v9, outbox propio, Hangfire o workflows; qué reemplaza).
- [x] `docs/architecture/overview.md`: diagrama con Notifications, Mailpit, flujo ReplySent → Delivery → EmailDelivered.
- [x] `docs/limits.md`: quitar "in-memory stores", agregar lo que sigue en memoria (runs activos) y que el alcance es por run.
- [x] README del experimento: cómo ver los correos en Mailpit, cómo resetear la base.
- [x] ADR 0014: actualizar mención a "no hay outbox ni inbox".

### Verification Plan
- `grep -rn "InProcessEventBus\|In-memory stores" docs README.md` → sin resultados obsoletos.
- Links relativos de los docs nuevos resuelven (`ls` de cada ruta citada).

### Phase Summary
_(cerrada 2026-12-15)_
- ADR nuevas en inglés, con el formato de las existentes (Status, Decision, Alternatives discarded and why, Evidence) y en la tabla de `docs/adr/README.md`:
  - `0015-postgres-schema-per-module.md`: base `hitl`, tabla de schemas (`mailbox`, `replies`, `notifications`, `wolverine`) con sus tablas reales (en `replies`: `runs`, `sent_replies`, `approvals`, `rejections`, `audit_entries`, `tickets` con `Order` owned, `inbound_emails`), cada dueño migra su schema y guarda su historial ahí; Wolverine crea el suyo al arrancar; `IDbContextFactory` por operación sin `IUnitOfWork`; tickets sembrados con clave (language, id); alcance por run; `runs.sent` en jsonb con el estado de entrega; sesiones MAF en memoria y runs huérfanos `Failed` al arrancar; adapters en memoria sin connection string.
  - `0016-wolverine-for-module-messaging.md`: Wolverine 7.1.1 oculto tras `IEventBus` / `IIntegrationEventHandler<T>` (`WolverineEventBus` + `IntegrationEventMessageHandler<T>` + `AddInfrastructure`), handlers en la carpeta del agregado en Presentation, repositorios que despachan dentro del outbox, un solo salto (traducción a evento de integración antes del outbox, contraste con Evently y `PublishDomainEventsFromEntityFrameworkCore`), flujo ReplySent → Delivery → EmailDelivered/EmailFailed → MarkDelivery con el gate, reintentos genéricos 0,5/2/5 s y `Failed` al tercer intento, STARTTLS por defecto. Alternativas: MassTransit v9, outbox propio + Quartz, Hangfire, motor de workflows, `InProcessEventBus`, Wolverine como mediador.
- `docs/architecture/overview.md`: diagrama de procesos con Replies ↔ Notifications (Wolverine), Mailpit y los schemas de `hitl`; sección nueva "How a sent reply reaches the customer" con el flujo completo hasta el chip de la bandeja; Layout con `MarkDelivery/`, `Database/`, los handlers de integración en `Runs/`, el módulo Notifications, sus tests y la AppHost sin "to come".
- `docs/limits.md`: la viñeta de almacenamiento ahora en negrita ("What is saved and what is not"), enlaza ADR 0015 y nombra lo que sigue en memoria (sesión del agente, run pausado, gate); viñeta nueva "Everything counts per run". "In-memory stores" ya no estaba (se quitó en la fase 2).
- README: intro con la entrega por correo, párrafo de Mailpit (UI desde el dashboard, `MAILPIT_URL` del smoke, enlace a run.md), cómo resetear la base (`docker volume rm hitl-send-reply-postgres`), stack con Wolverine/MailKit/Mailpit, 16 ADR, carpetas y tests de Notifications. `docs/guides/run.md` ya cubría `MAILPIT_URL` y el volumen: solo se corrigió "will be delivered" y el comentario de `dotnet test`.
- ADR 0014: ya no decía "no hay outbox ni inbox" (se corrigió en la fase 3); se ajustó lo que quedaba viejo: diagrama ("EF Core stores (in-memory without a database)"), ledger con adaptador Postgres, el log de emails entrantes en Postgres, la Evidence sin "the verdict events" (borrados en la fase 2) y un enlace a 0015/0016 con la mención de Notifications.
- `docs/architecture/hitl-flow.md`: los demos se recrean con ids nuevos porque las sesiones no sobreviven, no porque "the Agent API keeps runs in memory".
- Verificado: `grep -rn "InProcessEventBus\|In-memory stores" docs README.md` solo encuentra las menciones históricas de las ADR 0015/0016 (qué reemplazaron y por qué se descartó), ninguna obsoleta; todos los links relativos de README, run.md, limits, overview, hitl-flow y ADR 0014–0016 resuelven (`[ -e ]` por cada uno); `dotnet build HitlSendReply.slnx` → 0 warnings, 0 errores. No se tocó código.
- `tests/last-run.txt` regenerado con `dotnet test HitlSendReply.slnx` (Docker): 254 tests, 252 pasan, 2 omitidos (gate del juez sin `LAB_EVAL=1`), 0 fallidos. README y `hitl-flow.md` dicen 252. Una línea `Passed` salió partida en el log de consola (stdout de otro proyecto en paralelo) y se armó a mano en el archivo.

## Final Recap
El experimento pasó de guardar todo en memoria a una app modular persistida y con entrega real:
- **Fase 1:** Aspire con una base `hitl` y Mailpit; la Web en el schema `mailbox`.
- **Fase 2:** Replies en Postgres (schema `replies`, EF Core, `IDbContextFactory` por operación, tickets sembrados, alcance por run, ports async); `GET /api/runs/{id}` sobrevive a reinicios; runs huérfanos `Failed` al arrancar; limpieza de `CheckEdit` y de eventos de dominio sin handler.
- **Fase 3:** Wolverine 7.1.1 como bus entre módulos, oculto tras `IEventBus` / `IIntegrationEventHandler<T>`; outbox e inbox en el schema `wolverine`; el repositorio despacha los eventos de dominio dentro del outbox y el evento de integración se guarda en la misma transacción que el run (un salto).
- **Fase 4:** módulo Notifications: agregado `Delivery`, entrega SMTP con MailKit (STARTTLS por defecto, texto plano solo para Mailpit), idempotente por (run, ticket, hash), 3 intentos con reintentos genéricos y dead letters.
- **Fase 5:** el estado de entrega vuelve a Replies (`EmailDelivered` / `EmailFailed` → `MarkDelivery`, guardado en `replies.runs.sent`, el primer reporte gana, espera el gate del run activo) y la bandeja muestra En cola / Entregado / Fallido; el smoke lo verifica, también en Mailpit.
- **Fase 6:** ADR 0015 y 0016, overview con el flujo de entrega, limits, README y ADR 0014 alineados con lo construido.
Límites conocidos (en `docs/limits.md`): hueco entre `sent_replies` y el outbox, un correo puede salir dos veces, una sola instancia de API, dead letters sin replay, compilación de handlers en runtime.

## Deployment Plan
Es un experimento local (Aspire), sin ambiente desplegado. Para llevar una máquina con una versión anterior a esta:
1. `git pull` y `dotnet build HitlSendReply.slnx` → 0/0.
2. Con el AppHost detenido, `docker volume rm hitl-send-reply-postgres` si el volumen viene de antes de la fase 1 (la base `mailbox` antigua queda sin uso) o si se quiere partir limpio. Matar procesos huérfanos: `pkill -f "experiments/hitl-send-reply/src/frontend"`.
3. `dotnet run --project HitlSendReply.AppHost` (Docker). Al arrancar, la Web migra `mailbox`, la API migra `replies` y `notifications` y Wolverine crea `wolverine`; no hay pasos manuales de migración.
4. Comprobar: `/health` 200 en API y Web; abrir Mailpit desde el dashboard; aprobar una respuesta y ver el chip "Delivered".
5. Smoke: `MAILPIT_URL=http://localhost:<puerto mailpit> node tests/e2e/smoke.mjs` → `smoke: OK`; restaurar capturas con `git checkout -- docs/images` si no se quieren actualizar.
Si algún día se despliega fuera de Aspire: configurar la sección `Smtp` (host, puerto, remitente; STARTTLS queda por defecto) en vez de la connection string `mailpit`, generar los handlers de Wolverine con `codegen write` y cargarlos estáticos, y mantener una sola instancia de la API (ver `docs/limits.md`).
