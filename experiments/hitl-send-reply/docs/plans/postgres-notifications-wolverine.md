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
Status: In progress

- [ ] Paquetes en Replies.Infrastructure: `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions` (snake_case), `Microsoft.EntityFrameworkCore.Design` en el proyecto de arranque de migraciones.
- [ ] `Infrastructure/Database/RepliesDbContext` con `HasDefaultSchema("replies")`, historial de migraciones en `replies`, y `IEntityTypeConfiguration<>` por tabla en `Infrastructure/Database/Configurations/` (estilo Evently).
- [ ] Tablas: `runs` (agregado `Run`, con asunto del email), `sent_replies` (único `run_id, ticket_id, text_hash`), `approvals` (ledger), `review_history`, `audit_entries`, `tickets` + `orders` (clave `language, id`), `inbound_emails` (log de idempotencia del email entrante).
- [ ] Siembra de tickets con `HasData` desde `SampleTickets` (inglés y español) en la migración inicial `InitialReplies`.
- [ ] Repositorios EF en las carpetas existentes (`Infrastructure/Repositories`, `Approval`, `Audit`, `Gateway`, `Runs`): `EfRunRepository`, `EfTicketRepository`, `EfReviewHistory`, `EfApprovalLedger`, `EfAuditLog`, `EfReplyGateway`, `EfInboundEmailLog`. Todos filtran por `RunContext.RunId` donde corresponda.
- [ ] `RunContext` gana `RunId`; `Pipeline.Create` lo fija al abrir el scope.
- [x] Ports async (antes de EF, todo aún en memoria): `IRunRepository` (`FindAsync`, `AddAsync`, `UpdateAsync`), `ITicketRepository.FindAsync`, `ITicketDirectory.ForAsync`, `IApprovalLedger`, `IReviewHistory`, `IReplyGateway`, `IAuditLog`, `IInboundEmailLog`; `PublishPolicy` y handlers ajustados; suites verdes.
- [ ] Cada store EF usa `IDbContextFactory<RepliesDbContext>` y guarda en la misma operación (sin `IUnitOfWork`); `EfReplyGateway.TrySendAsync` se apoya en el índice único para no duplicar.
- [ ] `Run` guarda `Mode` y `Scenario`; `PendingReviews` y `Sent` del run en jsonb. `GetRun` arma el DTO desde el run y la auditoría guardada, con o sin sesión activa.
- [ ] `DependencyInjection.AddRepliesModule(configuration)`: con connection string `hitl` registra los adapters EF; sin ella, los en memoria (tests unitarios y evals siguen sin Docker). Migración aplicada al arrancar la API (igual que la Web).
- [ ] `IActiveRuns` sigue en memoria (sesión MAF).
- [ ] Prueba de arquitectura: Application y Domain no referencian `Microsoft.EntityFrameworkCore`.

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0/0.
- `dotnet test` en UnitTests, Evals, ArchitectureTests → mismos conteos que antes (60, 12+2 skip, 14+, 10) más los nuevos.
- Tests de integración nuevos con Testcontainers (`tests/HitlSendReply.Modules.Replies.IntegrationTests/Database/`): crear run, enviar respuesta, reabrir con otro `DbContext` y leer el run y `sent_replies`; segundo `TrySend` igual devuelve `false`; tickets sembrados en ambos idiomas.
- IntegrationTests existentes (84) siguen verdes, en memoria.
- Smoke de Aspire → `smoke: OK`; tras reiniciar la API, `GET /api/runs/{id}` de un run terminado sigue respondiendo.

### Phase Summary
_(write when phase completes)_

## Phase 3: Wolverine como bus entre módulos (outbox en Replies)
Status: Not started

- [ ] Paquetes `WolverineFx`, `WolverineFx.EntityFrameworkCore`, `WolverineFx.Postgresql` (fijar versión estable más reciente compatible con .NET 10).
- [ ] API `Program.cs`: `UseWolverine(opts => …)` con `PersistMessagesWithPostgresql(hitl, "wolverine")`, `UseEntityFrameworkCoreTransactions()`, `Policies.UseDurableLocalQueues()`, `Policies.AutoApplyTransactions()`; descubrimiento de handlers solo en los ensamblados `*.Presentation` de cada módulo (los integration event handlers viven en Presentation, como Evently).
- [ ] Borrar `InProcessEventBus`; `IEventBus` se implementa con `IDbContextOutbox`/`IMessageBus` de Wolverine en `Common.Infrastructure/EventBus/WolverineEventBus`, de modo que publicar ocurre en la misma transacción que el `SaveChanges` del módulo.
- [ ] `ReplySentIntegrationEvent` (en `Replies.IntegrationEvents`) lleva: `RunId`, `TicketId`, `TextHash`, `Recipient`, `Channel`, `Subject`, `Text`, `OccurredAt`. Un parámetro por línea.
- [ ] `ReplySentDomainEventHandler` publica por el outbox; ya no hay ventana de pérdida entre guardar y publicar.
- [ ] Prueba de arquitectura: ningún módulo referencia `Wolverine` fuera de Infrastructure/Presentation y `Common.Infrastructure`.

### Verification Plan
- `dotnet build` → 0/0; todas las suites anteriores verdes.
- Test de integración (Testcontainers): enviar respuesta y comprobar fila en `wolverine.wolverine_outgoing_envelopes` o el mensaje recibido por un handler de prueba; si `SaveChanges` falla, no queda mensaje publicado.

### Phase Summary
_(write when phase completes)_

## Phase 4: Módulo Notifications (entrega SMTP a Mailpit)
Status: Not started

- [ ] Proyectos `src/backend/modules/Notifications/HitlSendReply.Modules.Notifications.{Domain,Application,Infrastructure,Presentation,IntegrationEvents}` agregados a `HitlSendReply.slnx`, con `AssemblyReference` en cada capa como Replies.
- [ ] Domain: agregado `Delivery` (`DeliveryId`, `RunId`, `TicketId`, `TextHash`, `Recipient`, `Subject`, `Body`, `Status` = `Queued | Delivered | Failed`, `Attempts`, `LastError`, `DeliveredAt`), eventos de dominio `DeliveryDelivered`/`DeliveryFailed`, `DeliveryErrors`; `Domain/Abstractions/Repositories/IDeliveryRepository`, `Domain/Abstractions/Gateway/IEmailSender`.
- [ ] Application: `Deliveries/QueueDelivery/` (command, idempotente por run+ticket+hash), `Deliveries/SendDelivery/` (command que llama `IEmailSender` y marca estado), handlers de eventos de dominio que publican `EmailDeliveredIntegrationEvent` / `EmailFailedIntegrationEvent`.
- [ ] Infrastructure: `NotificationsDbContext` schema `notifications`, tabla `deliveries` (único `run_id, ticket_id, text_hash`), migración `InitialNotifications`; `Gateway/SmtpEmailSender` con MailKit (paquete `MailKit`) contra la connection string `mailpit`; `SmtpOptions` (Options pattern, remitente `support@example.com`); `DependencyInjection.AddNotificationsModule`.
- [ ] Presentation: `IntegrationEvents/ReplySentIntegrationEventHandler` (Wolverine, inbox durable) que despacha `QueueDelivery` y luego `SendDelivery` por cola local durable; reintentos 3 con backoff (`OnException<SmtpException>().RetryWithCooldown(...)`), al agotar marca `Failed`.
- [ ] Endpoint opcional `GET api/deliveries?runId=` solo si la UI lo necesita (decidir en Fase 5; por defecto no).
- [ ] Pruebas de arquitectura de Notifications (mismas reglas que Replies: capas, carpetas, endpoints internal sealed) y en `HitlSendReply.ArchitectureTests`: Notifications no referencia proyectos de Replies salvo `Replies.IntegrationEvents`, y viceversa.

### Verification Plan
- `dotnet build` → 0/0; suites verdes.
- Unit tests de `Delivery` (transiciones de estado, idempotencia).
- Integración (Testcontainers Postgres + SMTP falso en memoria): publicar `ReplySentIntegrationEvent` → fila `deliveries` en `Delivered`; con SMTP que falla siempre → `Failed` tras 3 intentos; publicar el mismo evento dos veces → una sola fila y un solo correo.
- Aspire: tras aprobar T-1001 en la bandeja, `curl -s localhost:<mailpit-ui>/api/v1/messages` muestra un mensaje a `ana.perez@example.com` con asunto `Re: …`.

### Phase Summary
_(write when phase completes)_

## Phase 5: Estado de entrega de vuelta en Replies y en la bandeja
Status: Not started

- [ ] `Run`/`SentReply` gana `DeliveryStatus` (`Queued | Delivered | Failed`), `Queued` al enviar.
- [ ] Replies.Presentation: `IntegrationEvents/EmailDeliveredIntegrationEventHandler` y `EmailFailedIntegrationEventHandler` (inbox durable) que despachan un command `Runs/MarkDelivery/` en Application.
- [ ] `SentReplyDto` en Contracts gana `DeliveryStatus` (string); `RunMapper` lo mapea.
- [ ] Web/Blazor: chip "En cola" / "Entregado" / "Fallido" en la respuesta enviada; la bandeja refresca el run (polling existente o al abrir).
- [ ] Ajustar el smoke `tests/e2e/smoke.mjs`: esperar "Entregado" y verificar el correo en la API de Mailpit (destinatario y asunto).

### Verification Plan
- `dotnet build` → 0/0; todas las suites verdes.
- Integración: evento `EmailDelivered` cambia `sent_replies.delivery_status` a `Delivered`; evento repetido no falla (idempotente).
- `node tests/e2e/smoke.mjs` con Aspire arriba → `smoke: OK`, captura muestra "Entregado"; restaurar `docs/images` si no se quiere actualizar capturas.

### Phase Summary
_(write when phase completes)_

## Phase 6: Documentación
Status: Not started

- [ ] ADR nueva `docs/adr/0015-postgres-schema-per-module.md` (una base, schemas, migraciones por módulo, tickets sembrados, alcance por run).
- [ ] ADR nueva `docs/adr/0016-wolverine-for-module-messaging.md` (por qué Wolverine y no MassTransit v9, outbox propio, Hangfire o workflows; qué reemplaza).
- [ ] `docs/architecture/overview.md`: diagrama con Notifications, Mailpit, flujo ReplySent → Delivery → EmailDelivered.
- [ ] `docs/limits.md`: quitar "in-memory stores", agregar lo que sigue en memoria (runs activos) y que el alcance es por run.
- [ ] README del experimento: cómo ver los correos en Mailpit, cómo resetear la base.
- [ ] ADR 0014: actualizar mención a "no hay outbox ni inbox".

### Verification Plan
- `grep -rn "InProcessEventBus\|In-memory stores" docs README.md` → sin resultados obsoletos.
- Links relativos de los docs nuevos resuelven (`ls` de cada ruta citada).

### Phase Summary
_(write when phase completes)_

## Final Recap
_(write when all phases complete: summary of the entire piece of work)_

## Deployment Plan
_(write when all phases complete: step-by-step deployment instructions)_
