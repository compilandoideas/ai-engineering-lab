# Módulo Orders: crear pedidos y preguntar por ellos

Hoy los pedidos son cinco, fijos en `SampleTickets.cs` y sembrados por migración. Este trabajo crea
el módulo **Orders** (clientes y pedidos con productos), una página para crearlos desde la web de
soporte, y hace que Replies los lea por un puerto: el agente consulta los pedidos del cliente y el
verificador de hechos compara contra ellos. Todo en `experiments/hitl-send-reply`.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

### Decisiones tomadas con el usuario (no reabrir)
- Alcance: **pedidos con contenido**. Productos por pedido (nombre, cantidad, precio unitario) y
  varios pedidos por cliente. Cambiar el estado a mano e historial quedan **fuera** (paso siguiente).
- Los pedidos viven en un **módulo nuevo `Orders`** dentro del backend, con las mismas capas que
  Replies y Notifications. No se amplía Replies ni se crea un servicio externo.
- Los pedidos se crean desde la **web de soporte** (página «Pedidos»). La web del cliente solo los muestra.
- El trabajo sin commit del worktree `lingcod` se **rescata primero** (Fase 0) y este módulo parte encima.

### Decisiones de quien escribió el plan (corregibles)
- **Replies no guarda pedidos.** Lee los del cliente por un puerto (`IOrderCatalog`, en
  `Common.Application`, implementado por Orders). El `Order` de Replies queda como modelo de lectura:
  «los hechos que una respuesta puede afirmar».
- **El ticket es por cliente** y deja de traer un pedido adentro: `Ticket.Order` pasa a `Ticket.Orders`.
  Canal, cerrado e idioma siguen siendo del ticket.
- **Número de pedido único por cliente**, no global. Los cinco pedidos de ejemplo repiten número en
  inglés y en español (`A-1042` es de Ana y de Lucía); así los sets de evaluación y los borradores
  guionados no cambian. Las herramientas del agente resuelven el pedido dentro del cliente del ticket.
- **Cliente nuevo → ticket nuevo.** Al crear un cliente en Orders se publica un evento de integración
  y Replies le abre un ticket por correo, en el idioma del cliente. Un remitente sin cliente sigue sin ticket.
- **Total calculado** como suma de las líneas. Moneda fija `USD`. Sin catálogo de productos: cada
  línea se escribe a mano.
- **Sin clave de modelo:** un ticket sin caso diseñado responde con un borrador armado desde el
  registro del pedido más reciente («Su pedido #X se despachó el…»). Los casos diseñados de
  `T-1001`…`T-1005` no cambian.
- Los adapters en memoria (`SampleTickets`, `InMemoryTicketRepository`) se mantienen para pruebas
  unitarias y evals, ahora con productos en cada pedido de ejemplo.
- Commits y push solo cuando el usuario lo pida. Records con un parámetro por línea. Código y
  comentarios en inglés como el resto; planes y ADR nuevos como los existentes.

## Phase 0: Rescatar el trabajo de `lingcod`
Status: Complete

- [x] Leer el diff completo y resumir qué contiene: ADR 0018 (etapa `Handoff`), migración `AddDeliveryCustomerMessage`, `OrderCard.razor`, docs e imágenes.
- [x] En `lingcod`: `dotnet build HitlSendReply.slnx` y las pruebas unitarias y de arquitectura.
- [x] Mostrar el resumen al usuario y, con su visto bueno, dejarlo en un commit en esa rama, subirla y abrir PR.
- [ ] Una vez fusionado el PR #9, traer `main` a la rama `compilandoideas/hitl-send-reply-orders` (hoy esta rama parte de la punta del PR #9, no de `main`).

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test` de los proyectos `UnitTests` y `ArchitectureTests` → todo verde.
- `git status --short` en la rama del PR → vacío.

### Phase Summary
Hecho el 2026-12-23. El trabajo quedó en la rama `compilandoideas/hitl-send-reply-next`, PR #9
(https://github.com/compilandoideas/ai-engineering-lab/pull/9), sin fusionar. El worktree `lingcod`
se eliminó desde Orca; la rama sigue. La rama de este plan (`compilandoideas/hitl-send-reply-orders`)
parte de la punta del PR #9: al fusionarlo, hacer rebase sobre `main`.

Además del commit original, el PR #9 lleva cuatro commits que salieron de la revisión de seguridad:
- `YamlDotNet` fijado en 18.1.2 (aviso GHSA-r5w3-c3gf-w53h; sin esto la restauración falla porque los warnings son errores).
- El correo de respuesta cita el mensaje del cliente, y reusa su asunto, solo si el remitente es la
  dirección del ticket (`Run.SenderIsCustomer`, migración `AddRunSenderIsCustomer`) y solo en
  respuestas al ticket del propio run. Un correo asociado por el id del ticket en el asunto no se cita.
- `docs/limits.md`: el remitente no se autentica (Mailpit no entrega SPF/DKIM/DMARC). Queda como
  límite documentado; autenticarlo de verdad es una decisión pendiente del usuario.

Verificación: build 0/0; 82 + 30 + 5 unitarias, 16 + 17 + 12 de arquitectura, 101 + 5 de integración (Docker), todo verde.

## Phase 1: Módulo Orders (dominio, casos de uso, Postgres, endpoints)
Status: Complete

- [x] Crear `src/backend/modules/Orders/` con cinco proyectos `HitlSendReply.Modules.Orders.{Domain,Application,Infrastructure,Presentation,IntegrationEvents}`; agregarlos a `HitlSendReply.slnx`.
- [x] Domain: `Customers/Customer`, `Orders/Order`, `Orders/OrderLine`, `Orders/OrderStatus`, `CustomerErrors`, `OrderErrors`, `ICustomerRepository`, `IOrderRepository`.
- [x] Reglas en `Order.Create`: al menos una línea; cantidad ≥ 1; precio ≥ 0; `Shipped`/`Delivered` exigen fecha de despacho; número único por cliente (se valida en el handler).
- [x] Application: `Customers/CreateCustomer`, `Customers/ListCustomers`, `Orders/CreateOrder`, `Orders/ListOrders` (filtro por cliente), `Orders/GetOrder`.
- [x] `Customer.Create` levanta `CustomerCreatedDomainEvent` y `CustomerCreatedDomainEventHandler` publica `CustomerCreatedIntegrationEvent` por el bus.
- [x] Infrastructure: `OrdersDbContext` con schema `orders`, configuraciones, repositorios EF y en memoria, `AddOrdersModule`, `PrepareOrdersDatabaseAsync`, migración `InitialOrders` con los clientes y pedidos de ejemplo.
- [x] Presentation: `CustomersEndpoints` (`POST`/`GET /api/customers`, `GET /api/customers/{id}/orders`) y `OrdersEndpoints` (`POST`/`GET /api/orders`, `GET /api/orders/{id}`).
- [x] Contratos en `src/shared/HitlSendReply.Contracts/Orders/`.
- [x] `HitlSendReply.Api/Program.cs`: registrar el módulo.
- [x] Pruebas: `tests/HitlSendReply.Modules.Orders.{UnitTests,ArchitectureTests,IntegrationTests}`.

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test tests/HitlSendReply.Modules.Orders.UnitTests` y `...Orders.ArchitectureTests` → todo verde.
- `dotnet test tests/HitlSendReply.Modules.Orders.IntegrationTests` (Docker) → todo verde.
- Con el AppHost arriba: `curl -s localhost:5080/api/customers` → JSON con los clientes de ejemplo; `POST /api/orders` con dos líneas → 201 con `total` igual a la suma.

### Phase Summary
Hecho el 2026-12-23, sin commit (el usuario decide cuándo).

Qué quedó:
- `Customer` (nombre, `Address` única en minúsculas, idioma `en`/`es`) y `Order` (número único por
  cliente, estado, fechas, líneas, `Total` calculado, moneda `USD`). `OrderLine` es una entidad con
  id propio y `Position`, para leer las líneas en el orden en que se escribieron.
- Sin número en la petición, el pedido toma el siguiente libre del cliente desde `A-2001`
  (los de ejemplo quedan por debajo).
- Datos de ejemplo en `Infrastructure/Seeding/SampleOrders.cs`, con ids deterministas (MD5 de una
  clave): los usa la migración (`HasData`) y los repositorios en memoria. Nueve clientes y nueve
  pedidos: los cinco pedidos existen una vez por idioma, cada uno con su cliente, y los nombres de
  producto van en el idioma del cliente. `chat-session-88` es un cliente cuya dirección no es un correo.
- El validador de `CreateCustomer` exige que la dirección sea un correo; el dominio solo que no esté vacía.
- Los mapeos a DTO viven en `Application/Services/OrderMappings.cs` (la regla de arquitectura no
  admite tipos sueltos en la raíz de Application).

Verificación:
- Build 0 errores, 0 warnings. Suite completa: 351 pasan, 2 omitidas (evals que piden clave de modelo).
  Orders: 27 unitarias, 11 de arquitectura, 5 de integración sobre Postgres.
- Con el AppHost arriba: `GET /api/customers` → 9 clientes; `POST /api/customers` (Camila Reyes) → 201;
  `POST /api/orders` con dos líneas → 201, `A-2001`, total 105.00; sin líneas → 400 `Orders.NoLines`;
  OpenAPI lista las cuatro rutas; en Postgres existe el schema `orders` junto a `replies`,
  `notifications` y `wolverine`.
- En el volumen de desarrollo quedó el cliente de prueba `camila.reyes@example.com` con un pedido.

Para la Fase 2: Replies todavía no conoce este módulo. Nadie consume `CustomerCreatedIntegrationEvent`.

## Phase 2: Replies lee los pedidos por un puerto
Status: Not started

- [ ] `Common.Application/Orders/IOrderCatalog.cs`: `Task<IReadOnlyList<OrderFacts>> ForCustomerAsync(string address, CancellationToken)`, con `OrderFacts` y `OrderLineFacts` como records. Orders lo implementa en Infrastructure (EF y en memoria).
- [ ] Replies Domain: `Order` gana `Lines`; `Ticket.Order` → `Ticket.Orders` (`IReadOnlyList<Order>`); `Ticket.Create` recibe la lista. Ajustar `SampleTickets` con líneas en cada pedido.
- [ ] Replies Infrastructure: la tabla `tickets` deja de tener el pedido embebido. `TicketConfiguration` sin `OwnsOne(Order)`; migración `TicketsWithoutEmbeddedOrder` que elimina esas columnas.
- [ ] `TicketRepository` y `TicketDirectory` (Postgres): arman el `Ticket` con sus pedidos consultando `IOrderCatalog` por el correo del cliente. Reemplazan a `SampleTicketDirectory` cuando hay base.
- [ ] `Presentation/Consumers/CustomerCreatedIntegrationEventHandler`: abre un ticket por correo para el cliente nuevo (comando `Tickets/OpenTicket`), idempotente por correo.
- [ ] `FactChecker.Check(text, orders, language)`: una referencia a pedido vale si es de alguno de los pedidos del cliente; fechas, montos y estados se comparan contra el pedido referido o, sin referencia, contra cualquiera. Montos válidos: total del pedido, precio unitario y subtotal de línea.
- [ ] `ClaimPatterns`: reconocer cantidad + producto («2 audífonos», "2 headphones") y marcar como problema una cantidad que no coincide con la línea o un producto que no está en ningún pedido.
- [ ] `PublishRules`, `LlmReplyJudge` y `RubricReplyJudge`: pasar todos los pedidos (con líneas) en vez de uno.
- [ ] `SupportTools`: `get_ticket` devuelve el ticket y la lista corta de pedidos; nueva `get_order(ticketId, orderNumber)` con las líneas, resuelta dentro del cliente del ticket. Actualizar las instrucciones del agente.
- [ ] `DemoReplies.For`: caso por defecto para tickets sin caso diseñado, con el borrador armado desde el pedido más reciente y juez `AlwaysClear`.
- [ ] `ListTicketsQueryHandler`, `TicketDto` y `OrderDto`: `Orders` en plural con líneas.
- [ ] Pruebas: actualizar las que usan `ticket.Order`; nuevas en `FactCheckerTests` y `FactCheckerSpanishTests` (segundo pedido del cliente, monto de línea, cantidad equivocada, producto inexistente, pedido de otro cliente); integración: crear cliente y pedido, enviar correo de ese cliente → el run encuentra ticket y la respuesta guionada se envía sola.

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test` de todos los proyectos `UnitTests` y `ArchitectureTests` → todo verde.
- `dotnet test tests/HitlSendReply.Modules.Replies.IntegrationTests` (Docker) → todo verde, incluida la prueba nueva de cliente creado → correo → respuesta.
- El set de evaluación sigue cargando: `dotnet test tests/HitlSendReply.Modules.Replies.UnitTests --filter Dataset` → verde, con las mismas cuentas por etiqueta que antes.

### Phase Summary
_(write when phase completes)_

## Phase 3: Pantallas
Status: Not started

- [ ] `Web.Client/Api/OrdersApiClient.cs` sobre los contratos de Orders; la Web ya reenvía `/api` a la API.
- [ ] `Web.Client/Pages/Orders.razor` (`/orders`): grilla de pedidos con filtro por cliente y detalle con las líneas.
- [ ] `Web.Client/Components/CreateCustomerDialog.razor` y `CreateOrderDialog.razor`: cliente (nombre, correo, idioma); pedido (cliente, número sugerido, estado, fechas, líneas que se agregan y quitan, total en vivo). Errores de la API (`ProblemDetails`) visibles en el diálogo.
- [ ] `MainLayout.razor`: enlace «Pedidos»; textos nuevos en `Labels.cs` y `Terms.cs`, inglés y español.
- [ ] Web del cliente: `Customers.Samples` deja de ser una lista fija y se lee de `GET /api/customers`; `OrderCard.razor` (rescatada en Fase 0) muestra todos los pedidos del cliente con sus líneas. Revisar CORS o el reenvío necesario, porque esa web es WebAssembly sin servidor propio.
- [ ] `tests/HitlSendReply.Web.UnitTests`: pruebas bUnit del diálogo de pedido (total en vivo, no deja guardar sin líneas).
- [ ] `tests/e2e/smoke.mjs`: paso nuevo que crea un cliente y un pedido con dos productos, escribe como ese cliente y espera la respuesta enviada; capturas nuevas en `docs/images/`.

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test tests/HitlSendReply.Web.UnitTests` → todo verde.
- Con el AppHost arriba: `node tests/e2e/smoke.mjs` → `smoke: OK`, y existen `docs/images/orders-list-1440-light.png` y `orders-create-1440-light.png`.
- Con clave de modelo (manual, opcional): crear un pedido con dos productos, preguntar «¿qué venía en mi pedido?» y revisar en la bandeja que la respuesta nombre los dos productos y pase el verificador.

### Phase Summary
_(write when phase completes)_

## Phase 4: Documentación
Status: Not started

- [ ] `docs/adr/0019-orders-are-their-own-module-read-through-a-port.md`: contexto, decisión y alternativas descartadas (ampliar Replies, servicio externo). Agregar a `docs/adr/README.md`.
- [ ] `docs/architecture/overview.md`: módulo Orders, el puerto `IOrderCatalog` y el evento `CustomerCreated`.
- [ ] `docs/guides/run.md` y `README.md`: cómo crear un cliente y un pedido y preguntar por él; nota de que sin clave la respuesta de un pedido nuevo es el borrador armado desde el registro.
- [ ] `docs/limits.md`: qué no verifica el verificador con productos (sinónimos, nombres parciales) y que el estado del pedido no se puede cambiar desde la pantalla.
- [ ] Regenerar `tests/last-run.txt`.

### Verification Plan
- `git grep -n 'SampleTicketDirectory\|ticket.Order\b' -- src docs` → sin resultados.
- Los enlaces relativos de `README.md` y `docs/` existen: `grep -o '](\([^)#]*\)' -r README.md docs | ...` sin rutas rotas (o el script del repo, si existe).
- `dotnet test HitlSendReply.slnx` completo (Docker) → todo verde; el total coincide con `tests/last-run.txt`.

### Phase Summary
_(write when phase completes)_

## Final Recap
_(write when all phases complete: summary of the entire piece of work)_

## Deployment Plan
_(write when all phases complete: step-by-step deployment instructions)_
