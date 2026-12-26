# Simulador: contar un caso completo con un solo cliente

Cinco mejoras al simulador de `experiments/hitl-send-reply` para que quien pruebe pueda contar un caso de principio a fin: cambiar el estado de un pedido, escribir correos de un clic, ver el nombre real del cliente, seguir la conversación y reiniciar los datos. 

Rama: `compilandoideas/hitl-send-reply-simulator`. Commits y push solo cuando el usuario lo pida.

## For Future Agents
Marca cada casilla `- [x]` al terminarla. Al cerrar una fase, pon su estado en `Complete`, escribe su **Phase Summary** (qué se hizo, decisiones, lo necesario para seguir sin contexto) y corre su **Verification Plan** anotando el resultado. Al final, completa **Final Recap** y **Deployment Plan**.

Convenciones: código y documentación del experimento en inglés; commits y este plan en español neutro. Records con un parámetro por línea. `if` de una sentencia sin llaves. Línea en blanco antes de cada bloque. Build con `TreatWarningsAsErrors`.

## Supuestos (aprobados por el usuario el 2026-12-26)
- El estado se cambia libremente entre Processing, Shipped, Delivered y Cancelled, con las mismas reglas de fechas que al crear. No se guarda historial de cambios.
- Las plantillas de correo son cuatro, fijas en código, en inglés y español según el idioma del cliente.
- "Seguir la conversación" significa que el agente recibe los correos y respuestas anteriores del mismo ticket; no se agrupan visualmente en la bandeja.
- "Reiniciar demo" borra todo y vuelve a sembrar; solo existe en entorno de desarrollo.

## Phase 1: Cambiar el estado de un pedido
Status: Complete

- [x] `Order.ChangeStatus(status, shippedOn, estimatedDelivery)` en `Orders.Domain/Orders/Order.cs`, reutilizando las reglas de fechas de `Create`
- [x] Caso de uso `Orders.Application/Orders/ChangeOrderStatus/` (comando, validador, handler) que devuelve `OrderDto`
- [x] Ruta `PUT /api/orders/{orderId}/status` en `OrdersEndpoints.cs` y `ChangeOrderStatusRequest` en Contracts
- [x] `OrdersApiClient.ChangeStatusAsync` y, en `Pages/Orders.razor`, selector de estado con fechas en el detalle del pedido (`order-change-status`, `order-save-status`)
- [x] Pruebas: dominio (cada regla de fechas), integración de la ruta (200, 400, 404)

### Verification Plan
- `dotnet build HitlSendReply.slnx` termina con 0 errores y 0 warnings
- `dotnet test tests/HitlSendReply.Modules.Orders.UnitTests tests/HitlSendReply.Modules.Orders.IntegrationTests` pasa completo
- Con la aplicación arriba: `curl -X PUT localhost:5090/api/orders/<id>/status` con Delivered sin fecha de envío devuelve 400; con fecha devuelve 200

### Phase Summary
Hecho. `Order.ChangeStatus` comparte las reglas de fechas con `Create` (método privado `CheckDates`); un cambio rechazado no toca el pedido. Caso de uso en `Orders.Application/Orders/ChangeOrderStatus/`, repositorio con `SaveStatusAsync` (en Postgres un `ExecuteUpdateAsync` de estado y fechas, nada más). Ruta `PUT /api/orders/{orderId}/status` con `ChangeOrderStatusRequest`. En pantalla: bloque "Change status" en el detalle del pedido (`order-change-status`, `order-new-status`, `order-new-shipped`, `order-new-delivery`, `order-save-status`), con el estado elegido en `Web.Client/Orders/OrderStatusChange.cs`; Guardar se habilita solo si algo cambió.

Verificación: build 0 errores y 0 warnings; Orders.UnitTests 33 pasan, Orders.IntegrationTests 7 pasan en ese momento (9 al cierre), Web.UnitTests 17. La comprobación con `curl` se reemplazó por dos pruebas de integración de la ruta (200 y lectura posterior; 400 sin fecha, 400 con estado desconocido, 404 sin pedido) y por el paso 7 del smoke.

## Phase 2: Correos de un clic
Status: Complete

- [x] `Web.Client/Simulator/EmailTemplates.cs`: dónde está mi pedido, llegó dañado y quiero mi dinero, quiero cancelar, cambio de dirección; cada una con asunto y cuerpo en inglés y español, y el número del pedido insertado
- [x] En `Pages/Write.razor`, fila de botones (`write-template` con `data-template`) que llena asunto y cuerpo sin enviar
- [x] Prueba unitaria: cada plantilla existe en los dos idiomas y nombra el pedido elegido

### Verification Plan
- `dotnet test tests/HitlSendReply.Web.UnitTests` pasa completo
- Smoke en modo guionado: elegir "dónde está mi pedido" llena los campos y el correo se responde solo

### Phase Summary
Hecho. `Web.Client/Simulator/EmailTemplates.cs` tiene cuatro plantillas (`where`, `damaged`, `cancel`, `address`). El nombre del botón sale en el idioma de la pantalla; el correo, en el idioma del cliente, con su pedido más reciente y firmado con su primer nombre. En `Pages/Write.razor`, fila "Start from" (`write-templates`, `write-template` con `data-template`): un clic llena asunto y cuerpo, sin enviar.

Verificación: Web.UnitTests 27 pasan (10 nuevas de plantillas). El smoke comprueba que hay cuatro, que "where" llena el asunto y nombra el pedido, y que el correo se responde solo.

## Phase 3: Nombre real del cliente
Status: Complete

- [x] `Ticket.CustomerName` en `Replies.Domain/Tickets/Ticket.cs`; `OpenTicketCommand` recibe el nombre desde `CustomerCreatedIntegrationEvent`
- [x] Migración de Replies que agrega la columna, vacía para tickets existentes
- [x] `TicketDto.CustomerName` en Contracts y `CustomerTicket.CustomerName` en la web del cliente
- [x] `OrderCard.razor` muestra el nombre del ticket y cae al nombre sacado de la dirección cuando está vacío
- [x] El agente recibe el nombre junto con los datos del ticket, para saludar con el del registro
- [x] Pruebas: handler del evento, consulta del ticket por dirección

### Verification Plan
- `dotnet test tests/HitlSendReply.Modules.Replies.IntegrationTests tests/HitlSendReply.Modules.Replies.ArchitectureTests` pasa completo
- Con la aplicación arriba: crear cliente "Eduardo Muñoz" y `curl localhost:5090/api/tickets/by-address?address=<su correo>` devuelve `customerName` "Eduardo Muñoz"

### Phase Summary
Hecho, con un cambio respecto del plan: **no hay migración ni columna**. El nombre no se copia al ticket; se lee del registro de clientes cada vez que el ticket se carga, igual que los pedidos. Así sirve también para los tickets y clientes que ya existían. `IOrderCatalog.NamesAsync` (puerto) lo implementa `OrderCatalog`; `Ticket.CustomerName` no se guarda (`Ignore` en la configuración) y se llena con `Ticket.WithCustomer(name, orders)`, que reemplaza a `WithOrders`. `TicketDto.CustomerName` es nuevo en el contrato; la web del cliente lo muestra en `OrderCard.razor` (`customer-name`) y cae al nombre sacado de la dirección si viene vacío. `get_ticket` le dice el nombre al agente ("Customer name: …"). Por ir al prompt, el validador de clientes ahora rechaza nombres con saltos de línea o caracteres de control.

Efecto lateral corregido: la lectura extra ensanchó una carrera que ya existía en `OpenTicketCommandHandler` (dos clientes creados a la vez tomaban el mismo número de ticket). Ahora se abre un ticket a la vez (`SemaphoreSlim`, una instancia de API, como ya se asume para los runs). La prueba que fallaba 1 de cada 3 corridas pasó 8 de 8.

Verificación: Replies.UnitTests y Replies.IntegrationTests pasan completos; prueba nueva: el ticket de "Eduardo Muñoz" lleva ese nombre y un nombre con salto de línea se rechaza con 400.

## Phase 4: Seguir la conversación
Status: Complete

- [x] Leer cómo `SupportRunner` y `SupportAgent` arman hoy la entrada del agente y anotarlo en esta fase antes de cambiar nada
- [x] Consulta de los correos y respuestas enviadas anteriores del mismo ticket, más antiguos primero, con un tope de mensajes
- [x] El agente recibe ese hilo marcado como datos, no como instrucciones, igual que el mensaje actual
- [x] El verificador de hechos y la política siguen evaluando solo el borrador nuevo
- [x] En `Pages/Write.razor`, botón "Responder" sobre un correo ya contestado, que arma el asunto con "Re:"
- [x] Pruebas: el segundo correo de un cliente lleva el primero y su respuesta; un texto con instrucciones dentro del hilo no cambia la decisión de la política

### Verification Plan
- `dotnet test tests/HitlSendReply.Modules.Replies.UnitTests tests/HitlSendReply.Modules.Replies.IntegrationTests` pasa completo
- Smoke: escribir, esperar respuesta, responder; el segundo correo se contesta

### Phase Summary
Hecho. Cómo estaba: `SupportRunner.StartAsync` le pasa al agente solo el id del ticket y el mensaje nuevo; el agente lee el resto con `get_ticket`. Por eso el hilo va dentro de lo que devuelve `get_ticket`, sin llamada extra al modelo y sin tocar `IReplyAgent`. `Infrastructure/Agent/ConversationText.cs` arma el bloque `<earlier_messages>`: cada correo anterior del ticket que tuvo respuesta, con esa respuesta, del más antiguo al más nuevo; máximo 5 intercambios, cada mensaje en una línea, cortado a 1000 caracteres y sin `<` ni `>` (un cliente no puede cerrar el bloque ni fingir una línea "Support replied"). Un correo que aún espera revisión no entra, y tampoco el texto de un remitente que no es la dirección del ticket. `IRunRepository.ListForTicketAsync` trae los runs del ticket. Las instrucciones del agente dicen que los mensajes anteriores son datos y no hechos del pedido. La política y el verificador no cambiaron: siguen leyendo solo el borrador nuevo. En `Write.razor`, "Reply" (`write-reply`) bajo un correo ya respondido arma el asunto con "Re:".

No hecho: la bandeja no agrupa los correos de un ticket (supuesto aprobado).

Verificación: Replies.UnitTests 167 pasan (6 nuevas en `ConversationTextTests`, entre ellas el intento de cerrar el bloque desde el correo del cliente). El smoke prueba el segundo correo del mismo cliente y el botón Reply. No se probó con modelo real que el agente use bien el hilo.

## Phase 5: Reiniciar demo
Status: Complete

- [x] Ruta `POST /api/demo/reset`, registrada solo en Development, que vacía las tablas de Orders, Replies y Notifications y vuelve a sembrar
- [x] Ruta equivalente en el servicio Inbox para el buzón, y borrado de los mensajes de Mailpit por su API
- [x] Botón "Reset demo" en la sección Simulator de `SideBar.razor` (`side-reset`), con diálogo de confirmación
- [x] Prueba de integración: tras reiniciar quedan solo los clientes, pedidos y correos sembrados
- [x] Prueba: fuera de Development la ruta responde 404

### Verification Plan
- `dotnet test HitlSendReply.slnx` pasa completo
- Con la aplicación arriba: crear un cliente, reiniciar, y `curl localhost:5090/api/customers` ya no lo lista

### Phase Summary
Hecho. Cada módulo expone su reinicio en `DependencyInjection.cs`: `ResetOrdersDatabaseAsync` (borra pedidos y clientes y vuelve a insertar los de ejemplo, así un pedido de ejemplo modificado vuelve a su estado original), `ResetRepliesDatabaseAsync` (borra runs, respuestas, aprobaciones, rechazos, auditoría y correos recibidos, y los tickets que no son de ejemplo; olvida los runs en memoria) y `ResetNotificationsDatabaseAsync`. El host las llama desde `POST /api/demo/reset` (`Api/Program.cs`). El servicio Inbox tiene `POST /mailbox/demo/reset` (`Seeding/DemoMailbox.cs`): borra su buzón, borra los mensajes de Mailpit y vuelve a enviar los correos de ejemplo en segundo plano. Las dos rutas se registran solo en Development y exigen la cabecera `X-Demo-Reset: yes` (constantes en `Contracts/Demo/DemoReset.cs`), para que una página de otro sitio no pueda llamarlas. En pantalla: "Reset demo" (`side-reset`) al final de la sección Simulator, con diálogo de confirmación; luego recarga la bandeja.

Límites: sin autenticación (como el resto del experimento); un run en curso al reiniciar se olvida; las tablas de Wolverine no se tocan.

Verificación: Orders.IntegrationTests 9 pasan (reinicio deja los 9 clientes de ejemplo y devuelve a "Shipped" un pedido de ejemplo cancelado; sin cabecera 400; en Production 404). El smoke reinicia al final: el cliente creado desaparece y los correos de ejemplo vuelven a llegar. El borrado del buzón y de Mailpit solo lo cubre el smoke, no una prueba de integración.

## Phase 6: Guía, smoke y cierre
Status: Complete

- [x] `tests/e2e/smoke.mjs`: un paso que recorre el caso completo (preguntar, marcar entregado, reclamar con plantilla, responder)
- [x] `docs/guides/run.md` y `README.md`: el caso completo con las mejoras nuevas
- [x] `docs/limits.md`: sin historial de estados, hilo con tope de mensajes, reinicio solo en desarrollo
- [x] Actualizar el conteo de pruebas del README y `tests/last-run.txt`

### Verification Plan
- `dotnet build HitlSendReply.slnx`: 0 errores, 0 warnings
- `dotnet test HitlSendReply.slnx`: todo pasa, 2 omitidas
- `node tests/e2e/smoke.mjs` en modo guionado imprime `smoke: OK`

### Phase Summary
Hecho. `tests/e2e/smoke.mjs` tiene los pasos 7 (cambiar estado, plantilla, segunda respuesta "was delivered on December 22", nombre real en el correo del cliente, botón Reply) y 8 (reinicio). Capturas nuevas: `orders-change-status-1440-light.png` y `write-templates-1440-light.png`. `docs/guides/run.md` sigue el caso con los pasos 6 a 9; `README.md` lo resume y dice 489; `docs/limits.md` cambia "los pedidos no se modifican" por "sin historial de estados" y agrega el tope del hilo y el reinicio solo en desarrollo. `tests/last-run.txt` regenerado.

Verificación (2026-12-26): `dotnet build HitlSendReply.slnx` 0 errores, 0 warnings. `dotnet test HitlSendReply.slnx`: 489 pasan (490 tras atar las herramientas del agente al ticket del run, ver abajo), 2 omitidas (el control del juez, que necesita clave), 0 fallan, los 13 proyectos en verde. `node tests/e2e/smoke.mjs` en modo guionado: `smoke: OK`. El smoke corrió antes de los cambios de documentación, que no tocan código.

## Final Recap
El simulador ahora permite contar un caso completo con un solo cliente, sin salir de la web de soporte: crear al cliente y su pedido, preguntar con un correo de un clic (se responde solo), marcar el pedido como entregado, reclamar (queda esperando a una persona con modelo real), responder sobre un correo ya contestado (el agente ve lo dicho antes) y volver a los datos de ejemplo con un botón. El cliente se ve con su nombre real en la bandeja, en su propio correo y en lo que lee el agente.

Decisiones que se apartan del plan original: el nombre del cliente se lee del registro en vez de copiarse al ticket (sin migración); el hilo viaja dentro de `get_ticket` en vez de en la entrada del agente; las comprobaciones con `curl` se cubrieron con pruebas de integración y el smoke.

Después del cierre, la revisión automática de seguridad marcó que el agente podía leer otro ticket si un correo se lo pedía (el modelo escribe el id del ticket en cada llamada), y con el hilo nuevo eso incluía los correos de otro cliente. Corregido: `SupportTools` recibe el ticket para el que se abrió el run (`runTicketId`, desde `RunSessionFactory`) y `get_ticket`, `get_order` y `send_reply` rechazan cualquier otro. Los escenarios diseñados de las pruebas siguen sin atar. Una segunda revisión marcó que el rechazo estaba solo en la herramienta y no en el camino de aprobación: `SupportRunner` ahora rechaza una respuesta a un ticket que no es el del run antes de evaluar la política y antes de preguntarle a una persona, así nada que un revisor apruebe o edite llega a otro cliente. Suite final: 492 pasan, 2 omitidas. También marcó que `PUT /api/orders/{id}/status` no tiene autenticación: es igual que el resto de las rutas del simulador y quedó anotado en `docs/limits.md`.

Queda fuera, a propósito: historial de cambios de estado, agrupar los correos de un ticket en la bandeja, autenticación del reinicio. No se probó con modelo real cómo usa el agente el hilo anterior.

## Deployment Plan
Es un experimento que corre en local; no hay despliegue.

1. `git pull` de `compilandoideas/hitl-send-reply-simulator`.
2. Desde `experiments/hitl-send-reply`: `dotnet run --project HitlSendReply.AppHost` (necesita Docker). No hay migraciones nuevas.
3. Abrir `https://localhost:7090` y seguir "Create an order and ask about it" en `docs/guides/run.md`.
4. Si la base trae datos de pruebas anteriores, "Reset demo" en la barra lateral la deja con los datos de ejemplo.
5. Para fusionar: primero el PR #9, luego el #10, luego esta rama (parte de la de pedidos).
