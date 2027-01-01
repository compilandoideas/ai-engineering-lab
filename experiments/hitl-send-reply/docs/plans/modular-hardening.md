# Endurecer la arquitectura modular

Cerrar seis huecos de la arquitectura modular de `hitl-send-reply` (monolito modular, DDD): concurrencia
optimista, consumidores que no repiten su efecto, contrato público por módulo, ids fuertemente tipados,
trazas y costo por comando, y health checks reales. Sin funciones nuevas para el usuario salvo ver
tokens y tiempo de cada respuesta en la bandeja.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

Contexto que no está en el código:

- Rama nueva desde `main`, después de fusionar el PR #12 (trae el CI y el mapa de concerns).
- Commits y push solo cuando el usuario lo pida. Commits en español; código, comentarios y docs del
  experimento en inglés.
- Estilo C# del usuario: records con un parámetro por línea; sin llaves cuando el cuerpo de un `if`
  es una sola sentencia; una línea en blanco entre una sentencia y el bloque que la sigue.
- Sin autenticación (ADR 0011). No agregar login en este plan.
- Comandos: `dotnet build HitlSendReply.slnx`, `dotnet test HitlSendReply.slnx` (necesita Docker),
  `node tests/e2e/smoke.mjs` con el AppHost arriba en modo guionizado
  (`env "Parameters__openai-api-key=" dotnet run --project HitlSendReply.AppHost --launch-profile http`).
- Punto de partida medido el 2026-12-27: 496 tests pasan, 2 omitidos.
- Las fases van en este orden a propósito: primero lo que cierra límites ya escritos en
  `docs/limits.md`, y los ids tipados al final porque tocan casi todos los archivos.

## Phase 1: Concurrencia optimista
Status: Complete

- [x] Token de concurrencia `xmin` de Postgres en `Run`, `Order`, `Customer`, `Delivery` y `Ticket` (`AggregateRoot.Version`, `IsRowVersion()` en cada configuración)
- [x] Migración `AddRowVersion` en los tres contextos (actualiza el snapshot; Npgsql no crea la columna porque `xmin` es de sistema)
- [x] `ConcurrencyConflictException` en `Common.Application`; los repositorios traducen `DbUpdateConcurrencyException`; `ExceptionHandlingDecorator` la devuelve como `Error.Conflict` (409)
- [x] `OrderRepository.SaveStatusAsync` filtra por la versión leída y lanza conflicto si no actualizó ninguna fila
- [x] Los consumidores `EmailDelivered` y `EmailFailed` ya lanzan al recibir un fallo, así que el bus reintenta y vuelve a leer el run: no hubo que cambiarlos
- [x] Tests: `RunConcurrencyTests` (3), uno en `OrdersApiTests`, `ExceptionHandlingDecoratorTests` (2)
- [x] `docs/limits.md` y `docs/production-concerns.md`

### Verification Plan
- `dotnet test HitlSendReply.slnx`: verde, con los tests nuevos.
- Los dos tests de conflicto fallan si se quita el token (comprobarlo una vez y anotarlo).

### Phase Summary
Hecho el 2026-12-27. Suite: 502 pasan, 2 omitidas, 0 fallan (antes 496).

Decisiones:
- El plan decía que `Ticket` quedaba fuera porque no se guardaba con EF. Era falso: tiene tabla. Como
  `Version` vive en `AggregateRoot`, todo agregado mapeado necesita configurarla; `Ticket` lleva el
  token aunque hoy nadie lo actualiza.
- La versión es una propiedad del agregado (`uint Version`, setter privado) y no una propiedad sombra,
  porque los agregados se leen sin seguimiento y se guardan con otro contexto: la versión tiene que
  viajar con el objeto.
- Los repositorios en memoria no versionan (solo se usan en pruebas y sin base de datos).
- El conflicto no se mezcla ni se reintenta para una persona: recibe 409 y vuelve a leer.

No comprobado: no quité el token para ver fallar los tests. El test del run solo puede pasar si
Postgres rechaza el guardado (espera `ConcurrencyConflictException`, que solo nace de
`DbUpdateConcurrencyException`), y el del pedido solo si el filtro por versión deja cero filas.

Hueco que queda, anotado en `limits.md`: una revisión reanuda al agente antes de guardar el run; con
varias instancias del API, si ese guardado choca, la respuesta ya pudo salir.

## Phase 2: Un evento repetido no repite su efecto
Status: Complete

Lo que ya había: Wolverine con colas locales durables (outbox, inbox y dead letters en el esquema
`wolverine`), la entrega se guardaba como `Queued` antes de enviar, y la clave única (run, ticket, hash
del texto) dejaba una sola fila. Faltaba lo que decía `docs/limits.md`: el correo podía salir dos
veces si el mismo evento llegaba dos veces a la vez, o si el API moría entre enviar y guardar.

- [x] Test que reproduce el doble envío (`Two_attempts_at_the_same_moment_send_one_email`): se vio fallar antes del arreglo
- [x] `Delivery.Claim`: `Queued` a `Sending`, cuenta el intento y guarda `ClaimedAt`; `SendDeliveryCommandHandler` guarda el reclamo antes de enviar y quien choca con el token de la fase 1 no envía
- [x] `MarkDelivered` y `RecordFailure` exigen un reclamo (`Deliveries.NotClaimed`)
- [x] `AbandonedDeliveries` (servicio en segundo plano, solo con base de datos): cada minuto reintenta las entregas con reclamo de más de 5 minutos (`Delivery.ClaimTimeout`); si el intento abandonado era el tercero, la entrega queda `Failed`
- [x] `Message-ID` estable por entrega (`delivery-<id>@<dominio del remitente>`)
- [x] Migración `AddDeliveryClaim` (columna `claimed_at`)
- [x] Los otros consumidores con el evento repetido: `EmailDelivered` y `EmailFailed` ya tenían test; se agregó `The_same_customer_announced_again_opens_no_second_ticket`
- [x] `docs/limits.md` y `docs/production-concerns.md`

### Verification Plan
- Test: el mismo evento entregado dos veces en paralelo produce un solo correo en el servidor falso y una sola fila.
- Test: cada uno de los otros consumidores, con el evento repetido, deja el mismo estado que con uno.
- `dotnet test HitlSendReply.slnx`: verde.

### Phase Summary
Hecho el 2026-12-27. Suite: 511 pasan, 2 omitidas, 0 fallan. AppHost guionizado sobre la base de
desarrollo existente (las migraciones nuevas se aplicaron sobre datos reales) y
`node tests/e2e/smoke.mjs`: `smoke: OK`. En Mailpit los correos de respuesta llevan
`Message-ID: delivery-<id>@example.com`.

Decisiones:
- `Attempts` ahora se cuenta al reclamar, no al terminar. Así un proceso que muere una y otra vez
  no puede enviar el mismo correo sin fin: el tercer reclamo abandonado deja la entrega `Failed`.
- Quien pierde la carrera del reclamo responde éxito con el estado que encuentra (`Sending`): el
  consumidor no lanza y el bus no reintenta. Quien ganó sigue vivo y termina el envío.
- Un reintento del bus tras un intento fallido encuentra la entrega otra vez en `Queued` y la
  reclama de nuevo: el flujo de tres intentos quedó igual que antes.
- El valor `Sending` se agregó al final del enum; la columna guarda el nombre, no el número.

No resuelto (queda escrito en `limits.md`): si el proceso muere después de que el servidor aceptó
el correo y antes de guardarlo, a los 5 minutos se envía de nuevo. Con SMTP no hay forma de saberlo;
el `Message-ID` igual permite descartar el segundo, pero Mailpit no lo hace.

## Phase 3: Health checks reales
Status: Complete

- [x] `/health` del API revisa la base de cada módulo (`orders-db`, `replies-db`, `notifications-db`) y que el servidor de correo acepte conexión SMTP (`mail-server`)
- [x] `/health` del Inbox revisa su base (ya lo hacía `AddNpgsqlDbContext` de Aspire) y el API HTTP de Mailpit
- [x] `/alive` queda como está (solo el proceso)
- [x] `/health` responde JSON con cada chequeo, su estado y su descripción
- [x] Test `HealthTests`: con la base detenida `/health` responde 503 y nombra `orders-db`; `/alive` responde 200
- [x] `docs/guides/troubleshooting.md` y `docs/production-concerns.md`

### Verification Plan
- `dotnet test HitlSendReply.slnx`: verde.
- AppHost arriba: `curl -s localhost:5080/health` responde `Healthy`; con el contenedor de Postgres detenido responde 503.

### Phase Summary
Hecho el 2026-12-27. Suite: 512 pasan, 2 omitidas. Con el AppHost arriba, `/health` del API
(:5080) y del Inbox (:5100) responden `Healthy` con todos sus chequeos.

Decisiones:
- `DatabaseHealthCheck<TContext>` vive en `Common.Infrastructure/Health`; la infraestructura de cada
  módulo ahora referencia `Common.Infrastructure` (antes no). Ningún test de arquitectura lo prohíbe.
- Base caída es `Unhealthy` (503): el servicio no puede trabajar. Servidor de correo caído es
  `Degraded` (200): las respuestas esperan como entregas y se reintentan.
- Las descripciones solo llevan el tipo de error, nunca el mensaje: podría traer el host o el usuario
  de la cadena de conexión. El test comprueba que no aparezca `Host=`.
- Paquete nuevo: `Microsoft.Extensions.Diagnostics.HealthChecks` 10.0.16.

No comprobado en la app real: detener el contenedor de Postgres del AppHost. Lo cubre el test, que
detiene un Postgres de Testcontainers bajo el API en marcha.

De paso se corrigió un test de la fase 2: `SettledAsync` tomaba `Sending` como terminado y
`A_refused_email_is_tried_three_times_then_failed` falló una vez; ahora espera `Delivered` o `Failed`
(4 corridas seguidas en verde).

## Phase 4: Contrato público por módulo
Status: Complete

- [x] Proyecto `HitlSendReply.Modules.Orders.PublicApi` con `IOrderCatalog`, `OrderFacts` y `OrderLineFacts` (antes en `Common.Application/Orders/`); no referencia nada de la solución
- [x] La infraestructura de Orders lo implementa y la de Replies lo lee; `Common.Application` deja de saber de pedidos
- [x] Tests en `tests/HitlSendReply.ArchitectureTests/Layers/SolutionTests.cs`: un módulo solo referencia `*.PublicApi` e `*.IntegrationEvents` de otro; el proyecto público no referencia nada de la solución
- [x] Orders agregado a la lista de módulos de esos tests (faltaba: ninguna regla de la solución lo revisaba)
- [x] ADR 0020; nota en el ADR 0019
- [x] `docs/architecture/overview.md`, sección Folders del README, mapa de concerns

### Verification Plan
- `dotnet test HitlSendReply.slnx`: verde.
- El test nuevo falla si Replies referencia `Orders.Application` (comprobarlo una vez con una referencia temporal).

### Phase Summary
Hecho el 2026-12-27. Tests de arquitectura: 17 pasan.

Comprobado: con una referencia temporal de `Replies.Infrastructure` a `Orders.Domain` (un
`typeof(Order)`), el test falla con "Replies.Infrastructure references
HitlSendReply.Modules.Orders.Domain". Referencia retirada y build limpio.

Decisiones:
- Se llama `PublicApi` y no `Contracts`: `HitlSendReply.Modules.Orders.Contracts` chocaba con
  `HitlSendReply.Contracts` (los contratos HTTP) y dentro del módulo Orders `Contracts.Orders` dejaba
  de resolver a ese espacio de nombres.
- Solo Orders tiene `PublicApi`: es el único módulo al que otro le pregunta algo. Los demás lo
  tendrán cuando haga falta.

Límite: la regla mira referencias de ensamblado. El primer intento de comprobarla usó una constante
de otro módulo y el test pasó igual: el compilador la copia y no deja referencia. Quedó anotado en
el ADR 0020.

## Phase 5: Trazas, duración y costo
Status: Complete

Los decoradores de validación, logging y excepciones ya existían en `Common.Application/Behaviors/`.

- [x] `TracingDecorator` (el más externo): un span por comando y consulta con nombre, módulo, duración y resultado (código de error, nunca su descripción), fuente `HitlSendReply.Application`
- [x] `MeteredChatClient`: span por llamada al modelo (agente y juez) con modelo, rol y tokens, fuente `HitlSendReply.Llm`; nunca guarda el prompt ni la respuesta
- [x] `ServiceDefaults` escucha `HitlSendReply.*`
- [x] `ModelUsageMeter` por run; `ActiveRun` copia el conteo al run cuando el agente se detiene o falla al partir; `Run.RecordUsage`; migración `AddRunModelUsage` (4 columnas)
- [x] `RunDto.Usage` y bloque `model-use` en los detalles de la bandeja (inglés y español); en modo guionizado dice que no se llamó a ningún modelo
- [x] Tests: `TracingDecoratorTests` (3), `MeteredChatClientTests` (6), `RunUsageStoreTests` (1); chequeo nuevo en `tests/e2e/smoke.mjs`
- [x] `docs/production-concerns.md` y `docs/limits.md`

### Verification Plan
- `dotnet test HitlSendReply.slnx`: verde.
- AppHost con modelo real: el dashboard de Aspire muestra el span del comando y el de la llamada al modelo; la bandeja muestra tokens distintos de cero.
- `node tests/e2e/smoke.mjs`: `smoke: OK`.

### Phase Summary
Hecho el 2026-12-27. Suite en verde. Con el modelo real, un correo de `li.wang@example.com`
terminó `Completed` y `GET /api/runs/{id}` devolvió `usage`: 4 llamadas, 2185 tokens enviados, 161
recibidos, 6663 ms. En modo guionizado `smoke: OK`, con el chequeo de que los detalles dicen que no
se llamó a ningún modelo.

Decisiones:
- "Costo" quedó en tokens y tiempo, no en dinero: el precio depende del modelo y cambia. Por eso
  el mapa de concerns lo deja en parcial.
- El conteo vive en la sesión del run (memoria) y se copia al run al sincronizar. Solo sube: una
  cifra menor que la guardada se ignora.
- `ModelUsage` es un value object (clase que hereda `ValueObject`): el test de arquitectura de
  Replies no acepta otra cosa en las carpetas de agregados.
- El cliente medido envuelve el modelo compartido y no lo libera al liberarse.

No comprobado: no abrí el dashboard de Aspire para ver los spans. Los tests los capturan con un
`ActivityListener`, y `ServiceDefaults` registra la fuente con comodín (`HitlSendReply.*`); que el
dashboard los muestre queda por mirar a ojo.

La captura `inbox-details-1440-light.png` no se actualizó: el bloque nuevo queda bajo el borde de
la imagen.

## Phase 6: Ids fuertemente tipados
Status: Complete

- [x] `TicketId`, `RunId`, `OrderId`, `CustomerId`, `DeliveryId` como `readonly record struct`, cada uno en el dominio de su módulo
- [x] Conversores de EF por id; las columnas no cambian de tipo (sin migración de datos)
- [x] Los contratos HTTP y los eventos de integración siguen con `string` y `Guid`: la conversión ocurre en el borde
- [x] Orden: Orders, luego Notifications, luego Replies; build y tests verdes entre cada módulo
- [x] `SupportTools` y `SupportRunner` comparan `TicketId` con `TicketId` (el control que hoy compara strings)

### Verification Plan
- `dotnet build HitlSendReply.slnx`: 0 errores, 0 advertencias.
- `dotnet test HitlSendReply.slnx`: verde.
- `node tests/e2e/smoke.mjs`: `smoke: OK` (confirma que el JSON hacia el navegador no cambió).

### Phase Summary
Hecho el 2026-12-27 en la rama `compilandoideas/hitl-send-reply-typed-ids`, creada sobre
`compilandoideas/hitl-send-reply-hardening` (PR #13). Decisión en ADR 0021.

- `IEntityId` (`Common.Domain`) es solo una marca: los ids de Orders y Notifications envuelven un
  `Guid`; los de Replies, un `string` ("T-1001" y el id del run).
- Cada `DbContext` declara un conversor por id en `ConfigureConventions`. `dotnet ef migrations
  has-pending-model-changes` dice que no hay cambios en los tres módulos, y un test por módulo lo
  sostiene (`The_model_matches_the_last_migration`).
- El borde convierte a mano: endpoints, consumidores de eventos de integración, herramientas del
  agente (`SupportTools`, `SendReplyArguments`) y las filas de los almacenes de registros
  (auditoría, aprobaciones, respuestas enviadas), que siguen con `string`.
- `TicketId.Matches` reúne la comparación tolerante (mayúsculas y espacios) que estaba repetida en
  cinco lugares; la igualdad del tipo sigue siendo exacta.
- `Delivery.RunId` y `Delivery.TicketId` siguen como `string`: son ids de otro módulo.
- El `Order` del dominio de Replies (la copia de lectura) sigue con `string`: no estaba en el alcance.
- `SampleOrders.CustomerId/OrderId` pasaron a `CustomerIdOf/OrderIdOf`: chocaban con los tipos.
- Para la consulta que aplica `upper()` a una columna convertida (`TicketRepository.FindAsync`) se
  lee la columna como texto con un cast `(string)(object)`.
- Los tests de arquitectura del dominio aceptan `IEntityId` como parte del modelo.
- Corrección tras la revisión de seguridad del commit `dae05f5`: `ReviewHistory.HasRejectionAsync`
  quitaba espacios solo al id consultado, así que un rechazo guardado como "T-1002 " dejaba de
  contar y el siguiente borrador podía enviarse sin una persona. Ahora normaliza ambos lados,
  `SendReplyArguments` quita los espacios al leer el id que escribe el modelo, y un test en
  Postgres lo sostiene (`A_rejection_is_found_however_the_ticket_id_was_typed`).

Verificado: build con 0 errores y 0 advertencias; suite 533 pasan, 2 omitidas, 0 fallan;
`smoke: OK` en modo guionizado; el JSON de `/api/customers` y `/api/orders` y el OpenAPI siguen
con `uuid` y `string` planos.

## Phase 7: Cierre
Status: Complete

- [x] `docs/production-concerns.md` y `docs/limits.md` al día con las fases 1 a 5
- [x] `tests/last-run.txt` regenerado (desde los `.trx`, no desde la consola: con todo en paralelo la consola pierde líneas) y el conteo de tests del README: 533
- [x] Fases 1 a 5: commit `7c0509b`, PR #13 sobre la rama del PR #12, CI verde
- [x] Fase 6 (ids fuertemente tipados): completa, en la rama `compilandoideas/hitl-send-reply-typed-ids`
- [x] Fase 6: commits `dae05f5` y `7d76973`, PR #14, CI verde, fusionado en `main` el 2027-01-01

### Verification Plan
- `dotnet test HitlSendReply.slnx`: verde. `node tests/e2e/smoke.mjs`: `smoke: OK`. `gh pr checks`: pass.

### Phase Summary
Todo está en `main` (commit de merge `3afcd1f`). El PR #12 se fusionó en `main`; el PR #13 se
fusionó once segundos después en la rama del #12, no en `main`, porque esa era su base. Las fases
1 a 5 llegaron a `main` con el PR #14, al que se le cambió la base a `main`: su rama ya contenía el
commit `7c0509b`. Las tres ramas se borraron. Suite al cierre: 533 pasan, 2 omitidas, 0 fallan.

Para la próxima vez con PR apilados: fusionar de abajo hacia arriba y esperar a que GitHub cambie
la base del siguiente a `main`, o cambiarla a mano antes de fusionar.

## Final Recap
Seis mejoras al monolito modular, sin cambiar lo que hace el producto:

1. **Concurrencia optimista.** Ejecuciones, pedidos, clientes y entregas llevan la versión de la
   fila (`xmin` de Postgres); un guardado sobre una versión vieja se rechaza con 409.
2. **Un evento repetido no repite su efecto.** Una entrega se reclama antes de hablar con el
   servidor de correo, un reclamo abandonado se retoma, y todos los intentos llevan el mismo `Message-ID`.
3. **Health checks reales.** `/health` revisa cada base de datos y el servidor de correo y nombra el que falla.
4. **Contrato público por módulo.** Un módulo se consulta por su proyecto `PublicApi` (ADR 0020), con prueba de arquitectura.
5. **Trazas y uso del modelo.** Cada comando, consulta y llamada a un modelo es un span sin texto
   de la conversación; cada ejecución guarda llamadas, tokens y tiempo.
6. **Ids fuertemente tipados** dentro de cada módulo (ADR 0021), sin migración. En el camino se
   corrigió una regresión de seguridad: un rechazo guardado con espacios en el id del ticket no se encontraba.

Lo que quedó fuera está en `docs/limits.md`. El trabajo siguiente (procedencia, presupuesto del
modelo, métricas de revisión, modelo de amenazas) está en `docs/plans/trust-and-evidence.md`.

## Deployment Plan
El experimento no se despliega: corre en la máquina de quien lo prueba.

1. `git pull` en `main`.
2. `dotnet run --project HitlSendReply.AppHost --launch-profile http`. Las migraciones se aplican al
   iniciar; las de este plan agregan la columna de uso del modelo y el estado de las entregas.
3. Comprobar `http://localhost:5080/health` (Healthy) y abrir `http://localhost:5090/inbox`.
4. Si la base local viene de una versión anterior y algo no cuadra: "Reset demo" en el menú lateral.
