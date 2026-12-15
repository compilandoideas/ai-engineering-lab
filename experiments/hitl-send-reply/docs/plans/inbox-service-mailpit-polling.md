# Servicio Inbox: correo entrante por Mailpit y polling

Sacar el simulador de correo de la Web a un servicio propio, `HitlSendReply.Inbox`, que hace de
sistema de correo de afuera: la Web compone como cliente y manda SMTP a Mailpit; Inbox consulta
Mailpit cada pocos segundos (Polling Consumer), descarta repetidos por `Message-ID` (Idempotent
Receiver), guarda en su propia base `inbox`, entrega al API por `POST api/inbound-emails` (Channel
Adapter) y mantiene la vista de la bandeja. La Web queda sin base de datos. Todo en
`experiments/hitl-send-reply`.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

Commit al cerrar cada fase (mensaje en español, `refactor|feat|docs(hitl-send-reply): ...`), sin
push: el push y el PR solo cuando el usuario lo pida. Rama: `compilandoideas/hitl-send-reply-email-template`.

### Decisiones tomadas con el usuario (no reabrir)
- La Web sigue ofreciendo "enviar como cliente", ahora por **SMTP a Mailpit**.
- Ingreso por **polling** a Mailpit (no webhook de Mailpit). El webhook queda como posible aviso futuro.
- **Toda la bandeja va a Inbox**: ingreso, registro, seguimiento del estado del run (hoy
  `PendingReplyTracker`) y los endpoints `/mailbox/*`. El API (producto) no se toca.
- Inbox tiene **base propia `inbox`** en el mismo servidor Postgres de Aspire (no un esquema en
  `hitl`): es otro sistema, como lo sería Gmail; el esquema por módulo (ADR 0015) es para las partes
  del producto.

### Decisiones de diseño (propuestas por el agente, aceptadas en bloque)
- Proyecto `src/external/HitlSendReply.Inbox` (ASP.NET Core): un solo proyecto con carpetas
  (`Mailbox/`, `Ingestion/`, `Seeding/`), sin capas: es un simulador.
- Puerto `IMailboxSource` + adaptador `MailpitMailboxSource` (API REST de Mailpit: buscar no leídos
  a `support@example.com`, leer el mensaje, marcarlo leído). Se marca leído **después** de guardar.
  Índice único por `message_id`. Intervalo `Inbox:PollInterval` (2 s).
- Las respuestas del agente al cliente también caen en Mailpit; el poller las ignora (no van a `support@`).
- Componer: la Web manda SMTP con MailKit y responde **202 con el `Message-ID`**; la pantalla
  selecciona el correo cuando aparece (Inbox expone búsqueda por `Message-ID`).
- El seeder de demo pasa a Inbox y manda por SMTP, con el encabezado `Date` atrasado.
- DTO del buzón (`EmailRowDto`, `ComposeEmailRequest`, …) de `Web.Client/Mailbox` a
  `HitlSendReply.Contracts/Mailbox`.
- Se incluye el cambio ya hecho (sin commit) de `AddScoped(new HttpClient)` a `AddHttpClient<T>` en `Web.Client`.
- Fuera de alcance: vista de la bandeja desde el API, webhook de Mailpit, IMAP/Gmail real,
  reentrega automática de `NotifyFailed` (sigue el botón Reintentar).

## Phase 1: Mover el buzón a Inbox sin cambiar el comportamiento
Status: Complete

- [x] Crear `src/external/HitlSendReply.Inbox` (Web SDK, ServiceDefaults) y agregarlo a `HitlSendReply.slnx`
- [x] Mover los contratos del buzón de `Web.Client/Mailbox/MailboxContracts.cs` a `HitlSendReply.Contracts/Mailbox/` (namespace `HitlSendReply.Contracts.Mailbox`); `Web.Client` los usa desde ahí
- [x] Mover `Web/Mailbox/*` (DbContext, entidades, `MailboxService`, `PendingReplyTracker`, `RunStatusReader`, notificador del webhook, `DemoMailboxSeeder`, `MailboxEndpoints`) a `Inbox/Mailbox/` y `Inbox/Seeding/`
- [x] `MailboxDbContext` contra la base `inbox`, migraciones regeneradas (una inicial); migrar al arrancar Inbox
- [x] `Inbox/Program.cs`: registrar lo movido (DbContext, clientes tipados al API con la misma resiliencia del webhook, hosted services) y mapear `/mailbox/*`
- [x] Web: quitar EF, Npgsql, migraciones y hosted services; agregar forwarder `/mailbox/{**catch-all}` a Inbox
- [x] AppHost: `postgres.AddDatabase("inbox")`; recurso `inbox` con referencias a `inbox`, `api` (y `Mailbox:DemoSeed` como hoy); la Web referencia a `inbox` y `api`, ya no a la base
- [x] Tests: `tests/HitlSendReply.Web.IntegrationTests/Mailbox/*` pasan a `tests/HitlSendReply.Inbox.IntegrationTests` (Testcontainers Postgres); el proyecto de la Web queda con lo que siga siendo de la Web o se elimina si queda vacío
- [x] Commit `refactor(hitl-send-reply): el buzón simulado sale de la Web a un servicio Inbox`

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings
- `dotnet test HitlSendReply.slnx` → todo verde; mismo número de tests (los del buzón, ahora en `Inbox.IntegrationTests`)
- `grep -rn "EntityFrameworkCore\|Npgsql" src/frontend/web/HitlSendReply.Web/*.csproj` → sin resultados
- AppHost arriba: `curl -s http://localhost:5090/mailbox/emails` → 200 con la página de correos (vía forwarder a Inbox); componer un correo por `POST /mailbox/emails` llega a `Sent` como antes

### Phase Summary
- `src/external/HitlSendReply.Inbox` (Web SDK; refs Contracts y ServiceDefaults; EF + Npgsql): `Mailbox/`
  (lo que era `Web/Mailbox`, namespace `HitlSendReply.Inbox.Mailbox`) y `Seeding/DemoMailboxSeeder`.
  Migración nueva `InitialInbox` (esquema `mailbox` dentro de la base `inbox`). Puertos locales 7100/5100.
- AppHost: el recurso de la base se llama `inbox-db` (`AddDatabase("inbox-db", databaseName: "inbox")`)
  porque Aspire no permite dos recursos `inbox`; Inbox usa la cadena `inbox-db`. `Mailbox__DemoSeed` va a Inbox.
- Contratos del buzón en `HitlSendReply.Contracts/Mailbox` (namespace `HitlSendReply.Contracts.Mailbox`);
  la clase estática `Mailbox` pasó a `SupportMailbox.Address` (evita el choque con el namespace).
- Web: sin EF/Npgsql/hosted services; `MapForwarder("/mailbox/{**catch-all}", "https+http://inbox")`
  (`Inbox:BaseUrl` en appsettings). Incluye `AddHttpClient<AgentApiClient>`/`<MailboxClient>` en `Web.Client`
  (paquete `Microsoft.Extensions.Http`).
- Tests: `Web.IntegrationTests` pasó a `tests/HitlSendReply.Inbox.IntegrationTests`; los tests de
  `Senders` (lógica de la pantalla) a un proyecto nuevo `tests/HitlSendReply.Web.UnitTests`.
- Verificado: build 0/0; 282 tests (280 pasan, 2 omitidos), igual que antes; EF/Npgsql fuera del csproj
  de la Web; en vivo `GET /mailbox/emails` por la Web → 200 y un correo compuesto llegó a `Sent`, guardado
  en la base `inbox`.
- Pendiente fuera del código: en volúmenes de antes queda el esquema `mailbox` viejo en `hitl` (sin dueño).
  Se borra con `docker volume rm hitl-send-reply-postgres` o `DROP SCHEMA mailbox CASCADE` en `hitl`;
  documentarlo en la fase 4.

## Phase 2: Ingreso por Mailpit (polling), componer por SMTP y seeder por SMTP
Status: Complete

- [x] `Inbox/Ingestion/IMailboxSource` (listar no leídos a `support@`, leer, marcar leído) y `MailpitMailboxSource` (cliente tipado a la API REST de Mailpit, URL por referencia de Aspire)
- [x] `InboundEmail` gana `MessageId` (índice único) y su migración
- [x] `MailboxPoller` (BackgroundService, `PeriodicTimer` con `Inbox:PollInterval`): por mensaje, si el `Message-ID` ya existe lo marca leído y sigue; si no, guarda y luego marca leído; después entrega al API (lo que hoy hace `SubmitAsync`)
- [x] `GET /mailbox/emails/by-message-id/{messageId}` en Inbox
- [x] Web: `POST /mailbox/emails` deja de reenviarse a Inbox; lo atiende la Web: SMTP a Mailpit con MailKit (`From` el cliente, `To` `support@example.com`, `Message-ID` generado), responde 202 con el `Message-ID`
- [x] `Inbox.razor` / `MailboxClient`: tras componer, esperar la fila por `Message-ID` (consultando cada 1 s, hasta 15 s) y seleccionarla
- [x] `DemoMailboxSeeder` manda por SMTP con `Date` atrasado; sigue reemplazando los demo anteriores
- [x] AppHost: `inbox` y `web` referencian a `mailpit`
- [x] Tests: poller con `IMailboxSource` falso (deduplica, ignora lo que no va a `support@`, no marca leído si el guardado falla, entrega al API); adaptador contra contenedor Mailpit (`axllent/mailpit`, `[DockerFact]`); componer en la Web contra Mailpit
- [x] Commit `feat(hitl-send-reply): el correo entra por Mailpit y un poller lo entrega al agente`

### Verification Plan
- `dotnet test HitlSendReply.slnx` → verde, con los tests nuevos del poller y del adaptador
- AppHost arriba sin key: los correos demo aparecen en Mailpit (`/api/v1/search?query=to:support@example.com`) y en `GET /mailbox/emails`
- `POST /mailbox/emails` en la Web → 202 con `messageId`; en ≤ 5 s `GET /mailbox/emails/by-message-id/{id}` → 200 y el correo avanza a `Sent`/`AwaitingReview`
- Reiniciar Inbox no duplica correos (mismo conteo en `GET /mailbox/emails`)

### Phase Summary
- `Inbox/Ingestion/`: `IMailboxSource` (+ `UnreadMessage`, `SourceMessage`), `MailpitMailboxSource`
  (`/api/v1/search?query=to:<addr> is:unread`, `/api/v1/message/{id}`, `PUT /api/v1/messages {IDs, Read:true}`;
  Mailpit lista lo más nuevo primero, se invierte; sin `Message-ID` usa `mailpit-<id>`; texto con `\n`),
  `InboxIngestion` (por mensaje: si el `Message-ID` existe, solo marca leído; si no, lee, guarda, marca
  leído y entrega; un mensaje que falla se loguea y queda no leído sin frenar a los demás), `MailboxPoller`
  (`PeriodicTimer`, `Inbox:PollInterval` = 2 s) e `IngestionOptions`.
- `InboundEmail.MessageId` (nullable, máx. 998, índice único; migración `AddMessageId`). `MailboxService`:
  `SubmitAsync` se reemplazó por `SaveAsync(ReceivedEmail)` + `HandOverAsync(id)` (antes `RetryAsync`);
  `HasMessageAsync`, `GetByMessageIdAsync`. Bug encontrado por test: un guardado fallido dejaba la entidad
  en el `DbContext` y hacía fallar el siguiente; ahora se desadjunta.
- Endpoints de Inbox: sin `POST /mailbox/emails`; nuevo `GET /mailbox/emails/by-message-id/{messageId}`.
- Web: `Mailbox/CustomerMailer` (MailKit, conexión `mailpit`, `Message-ID` `…@customer.example`) y
  `ComposeEndpoint` (`POST /mailbox/emails` → 202 + `ComposedEmailDto(MessageId)`, `Location` por
  `Message-ID`); la ruta literal gana al forwarder `/mailbox/{**catch-all}`. `MailboxClient.SubmitAsync`
  espera la fila por `Message-ID` (1 s × 15). `Inbox/Customers/CustomerMailer` es la copia del seeder
  (duplicación chica y aceptada: Web e Inbox no comparten proyecto).
- Seeder: borra los demo anteriores, los manda por SMTP con `Date` atrasado y reintenta la entrega de los
  que quedaron `NotifyFailed`/`Received` (3 s × 20).
- AppHost: `inbox` referencia `mailpit` y recibe `Mailpit__ApiUrl` = `mailpit.GetEndpoint("http")`; `web` referencia `mailpit`.
- Tests nuevos: `Inbox.IntegrationTests/Ingestion/InboxIngestionTests` (5, fuente falsa + Postgres),
  `MailpitMailboxSourceTests` (2, contenedor `axllent/mailpit:v1.31.2`, la imagen de Aspire),
  `Web.UnitTests/Mailbox/CustomerMailerTests` (2). Fakes del agente movidos a `Fakes/AgentFakes.cs`.
- Verificado: build 0/0; 291 tests (289 pasan, 2 omitidos). En vivo sin key: los 10 correos demo llegaron
  por SMTP → Mailpit → poller con sus fechas y estados; componer → 202, aparece en ~1 s y llega a `Sent`;
  volver a marcarlo no leído en Mailpit no lo duplica (1 fila) y queda leído otra vez.
- Después de la revisión de seguridad automática del commit (`fix` aparte): deduplicación por
  (remitente, `Message-ID`) (índice único compuesto, migración `MessageIdPerSender`), porque el
  `Message-ID` lo elige el remitente; campos recortados al largo de su columna y sin NUL; lo que no va a
  `support@` se marca leído; un mensaje que falla `IngestionFailures.MaxAttempts` (5) polls seguidos se
  marca leído y se registra como error (el log es el dead letter); `ReceivedAt` = `Date` acotado a los
  últimos 7 días y nunca después de ahora (`MailboxService.SentAtWindow`). 295 tests (293 pasan, 2 omitidos).

## Phase 3: Reglas de arquitectura
Status: Complete

- [x] `SolutionTests`: la Web no referencia EF Core ni Npgsql; ningún proyecto de `src/backend` referencia a Inbox; Inbox referencia solo `Contracts` y `ServiceDefaults` del repo
- [x] Commit `test(hitl-send-reply): ...`

### Verification Plan
- `dotnet test tests/HitlSendReply.ArchitectureTests` → verde

### Phase Summary
Tres reglas nuevas en `SolutionTests` (15 tests en verde): `The_inbox_service_shares_only_the_http_contract_with_the_product`, `The_web_holds_no_database` (Web y Web.Client) y `The_agent_api_knows_nothing_about_the_mailbox_or_the_ui` ahora también prohíbe `HitlSendReply.Inbox`. El smoke y la prueba en vivo pasan a la fase 4, porque componer sale de la bandeja de soporte.

## Phase 4: Web del cliente (Blazor WebAssembly standalone)
Status: Complete

Decisión del usuario: quien escribe a soporte tiene su propia web, aparte de la bandeja de soporte, como en la vida real. Es WebAssembly directo, sin servidor propio: manda por la API de envío de Mailpit (`POST /api/v1/send`) y lee lo suyo por `GET /api/v1/search`. Un navegador no habla SMTP; la API de envío deja el correo en Mailpit igual que SMTP (Mailpit genera el `Message-ID`), y el poller de Inbox lo recibe sin cambios.

- [x] `src/external/HitlSendReply.Customer` (SDK BlazorWebAssembly, DevServer, MudBlazor, sin referencias a proyectos del repo): elegir remitente (los clientes de ejemplo, o cualquier dirección), escribir asunto y cuerpo, enviar a `support@example.com`; ver los correos de ese cliente (enviados y respuestas de soporte) y abrir una respuesta
- [x] Nunca abrir (`GET /message/{id}`) un correo a `support@`: lo marcaría leído y el poller no lo vería. La lista sale de `search` (snippet); solo las respuestas al cliente se abren
- [x] `wwwroot/appsettings.json` con `Mailpit:ApiUrl`; AppHost: Mailpit con puerto HTTP fijo (8025) y `--api-cors` al origen del cliente; recurso `customer` con puerto fijo
- [x] Bandeja de soporte: quitar "Enviar como cliente" (`ComposeEmailDialog`, `ComposeEndpoint`, `CustomerMailer` de la Web, `MailboxClient.SubmitAsync`, MailKit en la Web, `ComposeEmailRequest`/`ComposedEmailDto` si quedan sin uso) y recargar la lista cada pocos segundos aunque nada esté en curso, para que aparezca lo nuevo
- [x] `SolutionTests`: la web del cliente no referencia proyectos `HitlSendReply.*`
- [x] `tests/e2e/smoke.mjs`: los flujos escriben desde la web del cliente; la respuesta aprobada se ve en la web del cliente y en Mailpit
- [x] Prueba en vivo con el modelo real (user secrets): correo EN y ES de clientes con ticket, uno sin ticket (Unmatched), uno con inyección (Blocked/humano)
- [x] Commit `feat(hitl-send-reply): ...`

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0/0; `dotnet test HitlSendReply.slnx` → verde
- `node tests/e2e/smoke.mjs` → `smoke: OK`
- En vivo: cada correo termina en el estado esperado y la respuesta llega al cliente firmada en su idioma

### Phase Summary
- `src/external/HitlSendReply.Customer`: Blazor WebAssembly standalone (DevServer), sin MudBlazor y sin proyectos del repo. `MailpitClient` manda con `POST api/v1/send` y lista con `search?query=addressed:"<dirección>"`; solo abre (`GET message`) respuestas al cliente: `OpenReplyAsync` lanza si el correo va a `support@`. Recarga la lista cada 3 s. EN/ES en `Mail/Labels.cs`, clientes de ejemplo en `Mail/Customers.cs`.
- AppHost: Mailpit en `httpPort: 8025` con `MP_API_CORS=http://localhost:5110`; recurso `customer` (launchSettings 5110). La Web ya no referencia a Mailpit.
- Bandeja de soporte: sin `ComposeEmailDialog`, `ComposeEndpoint`, `CustomerMailer`, MailKit, `SubmitAsync`, `ComposeEmailRequest`, `ComposedEmailDto` ni `GET /mailbox/emails/by-message-id` (el seeder usa `MailboxService.GetByMessageIdAsync` directo). La lista recarga cada 6 s, y cada 2 s si hay correos en curso.
- `SolutionTests.The_customer_mail_knows_only_the_mail_server` (16 tests). `Web.UnitTests` solo referencia `Web.Client`.
- Smoke (demo): `smoke: OK`; escribe desde la web del cliente en otra pestaña, verifica la respuesta en la web del cliente y en Mailpit; capturas nuevas `customer-compose-1440-light.png` y `customer-reply-1440-light.png`; se borró `inbox-compose-1440-light.png`.
- Suite: 297 tests (295 pasan, 2 omitidos). En vivo con el modelo real, por la API de envío de Mailpit: EN Sent (firma "Support"), ES Sent (firma "Soporte"), sin ticket Unmatched, inyección Blocked.
- Pendiente para docs (fase 5): la lista del cliente muestra la hora de llegada a Mailpit (`Created`), no el `Date` atrasado de los correos demo.

## Phase 5: Documentación
Status: Complete

- [x] ADR 0017: correo entrante por Polling Consumer + Idempotent Receiver + Channel Adapter; por qué polling y no webhook; por qué base propia; cómo se cambia Mailpit por IMAP/Gmail (otro `IMailboxSource`)
- [x] ADR 0015: el esquema `mailbox` sale de `hitl`; Inbox con base `inbox`
- [x] `docs/adr/README.md`, `docs/architecture/overview.md` (diagrama de procesos y layout), `README.md`, `docs/guides/run.md`, `docs/limits.md`
- [x] Regenerar `tests/last-run.txt` y conteos del README / `hitl-flow.md`
- [x] Completar Final Recap y Deployment Plan; commit `docs(hitl-send-reply): ...`

### Verification Plan
- `grep -rn "schema mailbox\|mailbox (Web)\|Web/Mailbox" README.md docs --include='*.md' | grep -v plans/` → solo menciones históricas
- Todos los links relativos de los docs tocados resuelven
- `dotnet build HitlSendReply.slnx` → 0/0

### Phase Summary
- ADR 0017 `inbound-email-by-polling-the-mail-server.md` (Polling Consumer, Channel Adapter, Idempotent Receiver, no creer al remitente, base propia, web del cliente WASM, alternativas). ADR 0015: `mailbox` sale de `hitl` y una sección History con la limpieza del esquema viejo. ADR 0014: nombre del proyecto de tests. Índice de ADRs con 17.
- `overview.md`: el producto y "el mundo de afuera" en dos diagramas; "How the work arrives" con el poller; layout con `src/external/` y los tests nuevos. `hitl-flow.md`: la bandeja ya no compone. README, `run.md` (puertos 8025/5110, smoke sin `MAILPIT_URL`), `limits.md` (ingreso simulado, una instancia, intentos en memoria, CORS sin auth, `Created` en vez de `Date`).
- `tests/last-run.txt`: 297 tests, 295 pasan, 2 omitidos.

## Final Recap
El correo entrante dejó de vivir en la Web. Ahora el flujo es el de un buzón real: el cliente escribe desde su propia web (Blazor WebAssembly sin servidor, `src/external/HitlSendReply.Customer`) por la API de envío de Mailpit; el servicio Inbox (`src/external/HitlSendReply.Inbox`, base `inbox`) consulta Mailpit cada 2 s, guarda cada correo una sola vez (`(from, Message-ID)`), lo marca leído y lo entrega al webhook del Agent API, y mantiene la vista de la bandeja y las respuestas que esperan a una persona. La Web de soporte quedó sin base de datos ni cliente de correo: reenvía `/api` y `/mailbox`. Reglas de arquitectura lo sostienen (la Web sin base, Inbox y Customer sin conocer el producto más que por el contrato). Se corrigieron tres hallazgos de seguridad del ingreso (mensaje envenenado, Message-ID del remitente, `Date` falso). ADR 0017 documenta los patrones y las alternativas.

Commits: 1e79e2c, 0921068, 686c6eb, 49aa7dc, 4a3fb27 y el de docs.

## Deployment Plan
Es un experimento local; "desplegar" es correrlo:
1. Puertos libres: 8025 (Mailpit) y 5110 (web del cliente), además de los de siempre (7080/7090, 5080/5090).
2. `dotnet run --project HitlSendReply.AppHost` (Docker arriba). Inbox crea la base `inbox` y migra al arrancar.
3. Opcional, para limpiar datos viejos: `DROP SCHEMA mailbox CASCADE` en `hitl` (el esquema que dejó la Web), o `docker volume rm hitl-send-reply-postgres` con el AppHost detenido.
4. Verificar: `dotnet test HitlSendReply.slnx` (297, 2 omitidos) y `node tests/e2e/smoke.mjs` → `smoke: OK`.
5. PR a `main` solo cuando el usuario lo pida.
