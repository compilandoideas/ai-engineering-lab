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
Hecho el 2026-12-23. Commit `c6fb5c3` en `compilandoideas/hitl-send-reply-orders`, sin subir.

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
- El cliente de prueba `camila.reyes@example.com` se borró del volumen de desarrollo en la Fase 2
  (se creó antes de que existiera quien le abriera ticket).

Para la Fase 2: Replies todavía no conoce este módulo. Nadie consume `CustomerCreatedIntegrationEvent`.

## Phase 2: Replies lee los pedidos por un puerto
Status: Complete

- [x] `Common.Application/Orders/IOrderCatalog.cs`: `ForCustomerAsync(address)` y `ForCustomersAsync(addresses)` (una lectura para varios clientes), con `OrderFacts` y `OrderLineFacts` como records. Orders lo implementa en `Infrastructure/Catalog/OrderCatalog.cs` sobre sus repositorios (sirve igual con Postgres y en memoria).
- [x] Replies Domain: `Order` gana `Lines` (`OrderLine`, objeto de valor); `Ticket.Order` → `Ticket.Orders`; `Ticket.Create` recibe la lista; `Ticket.WithOrders`. `SampleTickets` con líneas en cada pedido.
- [x] Replies Infrastructure: la tabla `tickets` deja de tener el pedido embebido. `TicketConfiguration` sin `OwnsOne(Order)`; migración `TicketsWithoutEmbeddedOrder`.
- [x] `TicketRepository` y `TicketDirectory` (Postgres): arman el `Ticket` con sus pedidos consultando `IOrderCatalog`. En memoria: `InMemoryTicketDirectory` (reemplaza a `SampleTicketDirectory`) y `DirectoryTicketRepository`.
- [x] `Presentation/Consumers/CustomerCreatedIntegrationEventHandler` + comando `Tickets/OpenTicket`, idempotente por dirección. `ITicketDirectory.AddAsync`.
- [x] `FactChecker.Check(text, orders, language)`.
- [x] `ClaimPatterns.Product(name)`: cantidad + producto.
- [x] `PublishRules`, `LlmReplyJudge` y `RubricReplyJudge`: todos los pedidos con líneas (`Agent/OrderText.cs`).
- [x] `SupportTools`: `get_ticket` con la lista corta de pedidos; nueva `get_order(ticketId, orderNumber)`. Instrucciones del agente actualizadas.
- [x] `DemoReplies.For`: caso por defecto armado desde el registro (`FromRecord`).
- [x] `ListTicketsQueryHandler`, `TicketDto`, `TicketOrderDto` (antes `OrderDto`) y `TicketOrderLineDto`.
- [x] Pruebas: `FactCheckerOrdersTests`, `SupportToolsTests`, `NewCustomerTests` (API en memoria), dos nuevas en `PostgresStoreTests` (Docker).

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test` de todos los proyectos `UnitTests` y `ArchitectureTests` → todo verde.
- `dotnet test tests/HitlSendReply.Modules.Replies.IntegrationTests` (Docker) → todo verde, incluida la prueba nueva de cliente creado → correo → respuesta.
- El set de evaluación sigue cargando: `dotnet test tests/HitlSendReply.Modules.Replies.Evals` → verde, con las mismas cuentas que antes.

### Phase Summary
Hecho el 2026-12-24, sin commit todavía.

Cómo quedó:
- **El ticket no guarda pedidos.** Cada vez que se carga un ticket (`TicketRepository.FindAsync`,
  `TicketDirectory.ForAsync`) se leen los pedidos de su cliente desde `IOrderCatalog`, por la
  dirección, del más reciente al más antiguo. Un pedido creado después de abrir el ticket aparece
  solo. Un cliente puede no tener pedidos.
- **Cliente nuevo → ticket.** `CustomerCreatedIntegrationEvent` → `OpenTicketCommand` → ticket por
  correo en el idioma del cliente, numerado desde `T-2001`, único entre los dos idiomas. Si la
  dirección ya tiene ticket, devuelve ese. `TicketMatcher` busca el id del asunto en inglés y luego
  en español (antes solo inglés).
- **Verificador con varios pedidos.** Si la respuesta nombra uno o más pedidos, todo se compara
  contra esos; si no nombra ninguno, contra todos. Un número de pedido que no es del cliente es un
  problema. Montos válidos: total, precio unitario y subtotal de línea. Productos: solo el nombre
  exacto (sin distinguir mayúsculas); con cantidad delante («2 x Cable tray», «5 ruedas de repuesto»)
  la cantidad debe coincidir; un producto de otro pedido que el nombrado es un problema. Una fecha
  sin año se prueba con cada año en que el registro tiene fecha (despacho en diciembre, entrega en enero).
  La sobrecarga `Check(text, order, language)` sigue para un solo pedido, con los mismos mensajes.
- **Agente.** `get_ticket` lista los pedidos sin productos (con un solo pedido, el texto es el de
  antes); `get_order` trae los productos y solo busca dentro del cliente del ticket.
- **Sin clave de modelo**, un ticket que no es `T-1001`…`T-1005` responde con lo que dice el registro
  de su pedido más reciente, o «todavía no hay pedidos asociados a su cuenta». Se marca como caso 1.
- **Datos de ejemplo duplicados a propósito:** `SampleTickets` (Replies, para pruebas y evals sin
  módulo Orders) y `SampleOrders` (Orders). La prueba
  `Every_sample_ticket_carries_the_orders_the_Orders_module_has_for_its_customer` falla si se separan.
- Sin base de datos, la API usa `InMemoryTicketDirectory` con el catálogo en memoria de Orders;
  fuera de un host (`Pipeline` suelto, evals) no hay catálogo y se usan los pedidos de `SampleTickets`.
- De la revisión de seguridad del commit de la Fase 1: `Customers.AddressTaken` ya no lleva la
  dirección en el texto (los errores terminan en logs).

Verificación:
- Build 0 errores, 0 warnings. Suite completa: 389 pasan, 2 omitidas (evals con clave). Replies:
  115 unitarias, 17 de arquitectura, 106 de integración; evals 12 como antes.
- Con el AppHost arriba, base de desarrollo existente (la migración quitó las columnas) y modelo en
  vivo: `GET /api/tickets?lang=es` trae cada ticket con su pedido y productos desde Orders;
  `POST /api/customers` (Pedro Soto, es) → ticket `T-2001`; `POST /api/orders` con dos líneas →
  `A-2001`, 170.00; correo «¿dónde está mi pedido?» → enviada sola «su pedido A-2001 fue enviado el
  20 de diciembre y se estima la entrega para el 27 de diciembre»; correo «¿cuántas ruedas de
  repuesto venían y cuánto costó cada una?» → enviada sola «incluía 5 ruedas de repuesto, cada una
  con un costo de 4.00 USD». El cliente `pedro.soto@example.com` queda en el volumen de desarrollo.

Para la Fase 3:
- La web del cliente **no** debe leer `GET /api/customers` (es WebAssembly sin servidor: la lista
  completa quedaría a la vista de cualquiera). Que lea solo lo del remitente con el que escribe:
  `GET /api/tickets?lang=` ya trae los pedidos con líneas por ticket.
- Un cliente creado antes de esta fase no tiene ticket (no hay relleno hacia atrás).

## Phase 3: Pantallas
Status: Complete

- [x] `Web.Client/Api/OrdersApiClient.cs` sobre los contratos de Orders.
- [x] `Web.Client/Pages/Orders.razor` (`/orders`, `/orders/{id}`): lista con filtro por cliente y detalle con las líneas, en el mismo armazón que la bandeja.
- [x] `Components/CreateCustomerDialog.razor` y `CreateOrderDialog.razor`; los errores de la API se ven en el diálogo.
- [x] `Components/SideBar.razor`: barra lateral compartida por la bandeja y pedidos, con el enlace «Pedidos». Textos en `Localization/OrderLabels.cs` (no en `Labels.cs`, que ya es largo).
- [x] Web del cliente: lee su ticket y sus pedidos de `GET /api/tickets/by-address?address=` (`Mail/TicketClient.cs`); `OrderCard.razor` muestra todos los pedidos con sus productos. CORS: la API abre **solo esa ruta** al origen de la web del cliente (`Customer:Origin`, que pasa el AppHost).
- [x] `tests/HitlSendReply.Web.UnitTests/Orders/OrderDraftTests.cs`: la lógica del diálogo vive en `Orders/OrderDraft.cs` y se prueba con xUnit (sin bUnit: no se agregó el paquete).
- [x] `tests/e2e/smoke.mjs`: paso 6 (cliente, pedido con dos productos, correo de ese cliente, respuesta) y capturas `orders-list-1440-light.png` y `orders-create-1440-light.png`.

### Verification Plan
- `dotnet build HitlSendReply.slnx` → 0 errores, 0 warnings.
- `dotnet test tests/HitlSendReply.Web.UnitTests` → todo verde.
- Con el AppHost arriba **sin clave de modelo** (`env "Parameters__openai-api-key=" dotnet run --project HitlSendReply.AppHost --launch-profile http`): `node tests/e2e/smoke.mjs` → `smoke: OK`.

### Phase Summary
Hecho el 2026-12-24, sin commit todavía.

- La página de pedidos reutiliza el armazón de la bandeja (`mail-shell`: barra lateral, lista, detalle)
  y sus clases; lo propio está al final de `app.css` (`order-*`). En teléfono la barra se pliega y un
  icono (`side-switch`) lleva a la otra pantalla.
- Crear un cliente deja la lista filtrada por él; crear un pedido lo abre. Estado «En preparación»
  no pide fecha de despacho; «Despachado» y «Entregado» la exigen (la API valida lo mismo).
- La web del cliente ya no tiene pedidos fijos: `Customers.Samples` solo sugiere direcciones. Una
  dirección creada en Pedidos muestra su ticket y pedidos; una desconocida, que no tiene ticket.
  Ruta nueva `GET /api/tickets/by-address` (consulta `Tickets/GetCustomerTicket`): responde por una
  sola dirección. El resto de la API sigue cerrado a otros orígenes (hay prueba).
- Verificación: build 0/0; Web.UnitTests 13; `smoke: OK` en modo guionado contra la base de
  desarrollo (quedan ahí los clientes `smoke.<n>@example.com` y `sofia.<n>@example.com` de las pruebas).
- El smoke está pensado para correr sin clave. Con clave el paso 6 igual debería pasar, pero los
  pasos 1 a 4 dependen de los borradores guionados.

## Phase 4: Documentación
Status: Complete

- [x] `docs/adr/0019-orders-are-their-own-module-read-through-a-port.md` y su fila en `docs/adr/README.md`.
- [x] `docs/architecture/overview.md`: módulo Orders, `IOrderCatalog`, `CustomerCreated`.
- [x] `docs/guides/run.md` (sección «Create an order and ask about it») y `README.md`.
- [x] `docs/limits.md`: varios pedidos en una respuesta, productos por nombre exacto, pedidos que no se pueden cambiar.
- [x] `tests/last-run.txt` regenerado.

### Verification Plan
- `git grep -n 'SampleTicketDirectory\|ticket\.Order\b' -- src docs ':!docs/plans'` → sin resultados.
- `dotnet test HitlSendReply.slnx` completo (Docker) → todo verde; el total coincide con `tests/last-run.txt`.

### Phase Summary
Hecho el 2026-12-24. Después del commit, la revisión de seguridad pidió dos ajustes al verificador
(hechos): el alcance se decide por oración (cada afirmación se compara con el pedido que nombra su
propia oración) y una cantidad que no se puede leer escala en vez de pasar. Suite completa: 406 pasan, 2 omitidas (evals con clave), igual que el
encabezado de `tests/last-run.txt`. El `git grep` no devuelve nada.

## Final Recap
Los pedidos dejaron de ser cinco registros fijos. Hay un módulo **Orders** (clientes y pedidos con
productos, schema `orders`, API y pantalla en la web de soporte). **Replies no guarda pedidos**: cada
ticket lee los de su cliente por `IOrderCatalog` al cargarse, así que el agente, el verificador de
hechos y el juez ven siempre lo que dice el registro. Un cliente nuevo recibe su ticket por un evento
de integración. El verificador entiende varios pedidos por cliente, montos de línea y cantidad +
producto; el agente tiene `get_order`. La web del cliente muestra los pedidos de la dirección con la
que escribe. Decisión y alternativas en el ADR 0019.

Pendiente fuera de este plan:
- Fusionar el PR #9 y traer `main` a esta rama (ítem abierto de la Fase 0).
- Cambiar el estado de un pedido desde la pantalla e historial (acordado como paso siguiente).
- Autenticación: ninguna ruta la tiene (ADR 0011); las de Orders tampoco.

## Deployment Plan
Es un experimento local; «desplegar» es correrlo.

1. `dotnet run --project HitlSendReply.AppHost --launch-profile http` (Docker arriba). Al iniciar, la
   API aplica sola las migraciones nuevas: `InitialOrders` (schema `orders`, con los datos de ejemplo)
   y `TicketsWithoutEmbeddedOrder` (quita las columnas del pedido de `replies.tickets`).
2. Un volumen de desarrollo anterior sirve tal cual. Para partir limpio: detener el AppHost y
   `docker volume rm hitl-send-reply-postgres`.
3. Puertos fijos que deben estar libres: 5080 (API; la web del cliente la llama directo), 5090 (web
   de soporte), 5110 (web del cliente), 8025 (Mailpit).
4. Probar: `http://localhost:5090/orders` → crear cliente y pedido → `http://localhost:5110`, escribir
   con ese correo → la respuesta aparece en su lista.
