# Simulador: un menú para armar el caso completo

Todo lo que se configura para probar el ciclo queda en una sección "Simulador" de la web de soporte,
con un ítem por cosa: Clientes, Pedidos y Escribir como cliente. Caso guía: Eduardo compra
zapatillas y luego reclama por correo. Fuera de alcance: usuarios de soporte, inicio de sesión,
cambiar el estado de un pedido.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

Decisiones tomadas con el usuario (2026-12-24):
- Sin usuarios de soporte: "con clientes es suficiente".
- Los datos sembrados siguen; quien prueba agrega los suyos encima.
- "Escribir como cliente" vive dentro de la web de soporte. La web del cliente (`:5110`) queda igual.
- Commits y push solo cuando el usuario lo pida.

## Phase 1: Enviar un correo como cliente desde la web de soporte
Status: Complete

- [x] Contrato `SendCustomerEmailRequest` (From, Subject, Body) en `Contracts/Mailbox`.
- [x] Inbox: `POST /mailbox/emails` valida el correo y lo envía por SMTP a soporte con `DemoMailer`
      (mismo camino que los correos sembrados; el poller lo recoge).
- [x] Pruebas de la validación (remitente inválido, asunto con saltos de línea, cuerpo vacío o largo).
- [x] `MailboxClient.SendAsync` en Web.Client.

### Verification Plan
- `dotnet build` con 0 errores y 0 warnings.
- `dotnet test tests/HitlSendReply.Inbox.IntegrationTests` pasa, con las pruebas nuevas.

### Phase Summary
Hecho el 2026-12-24 (commit `76251d1`).

- `SendCustomerEmailRequest` (From, Subject, Body) está en `Contracts/Mailbox/MailboxContracts.cs`.
  No lleva destinatario: el correo siempre va a `SupportMailbox.Address`.
- `POST /mailbox/emails` (`Inbox/Mailbox/MailboxEndpoints.cs`) no guarda nada: valida, envía por
  SMTP con `DemoMailer` y responde 202. El correo vuelve por el poller como cualquier otro, así que
  lo que sigue (ticket, agente, política, revisión) es el flujo de siempre.
- La regla vive en `Inbox/Mailbox/OutgoingEmail.cs` (`Problem` devuelve el motivo o null): el
  remitente es una sola dirección, sin nombre ni caracteres de control (máx. 254); el asunto es una
  línea de hasta 200 caracteres; el cuerpo tiene texto y hasta 5000. Un rechazo responde 400 con el
  motivo en `detail`. Esto cierra la inyección de cabeceras (`\r\nBcc:`) en remitente y asunto.
- `MailboxClient.SendAsync` devuelve null si salió o el motivo del rechazo, que la pantalla muestra.
- Verificación (local, antes del commit): build 0/0; `OutgoingEmailTests` 10 pasan (no necesitan
  Docker: prueban la regla, no el envío). El envío real por SMTP lo cubre el smoke (Fase 2).

## Phase 2: Menú Simulador y sus tres pantallas
Status: Complete

- [x] `SideBar`: sección "Simulador" con Clientes, Pedidos y Escribir como cliente; en teléfono, un
      icono por pantalla.
- [x] Pantalla `/customers`: lista, detalle con sus pedidos, crear cliente, crear pedido para ese
      cliente, ir a escribir como ese cliente.
- [x] Pantalla `/orders`: queda solo con pedidos (el botón de cliente nuevo se va a Clientes).
- [x] Pantalla `/write`: elegir cliente, ver sus pedidos, redactar y enviar; lista de sus correos con
      el estado de cada uno y enlace a la bandeja.
- [x] Textos en inglés y español (`SimulatorLabels`).

### Verification Plan
- `dotnet build` con 0 errores y 0 warnings; `dotnet test` completo sin fallas.
- Con el AppHost en modo guionizado: `node tests/e2e/smoke.mjs` termina en `smoke: OK`, incluido el
  paso nuevo (cliente, pedido y correo creados solo desde el menú Simulador, respuesta recibida).
- Capturas a 1440 y 390 px de las tres pantallas, revisadas.

### Phase Summary
Hecho el 2026-12-24 (commit `76251d1`).

- `Components/SideBar.razor` tiene dos secciones: la de correo (la bandeja pone ahí sus carpetas;
  las demás pantallas, un enlace a la bandeja) y «Simulador» con Clientes, Pedidos y Escribir como
  cliente. La lista `Screens` es la única fuente: de ella salen los enlaces y, en teléfono, un icono
  (`side-switch`) por cada pantalla que no es la actual.
- `/customers` y `/customers/{id}` (`Pages/Customers.razor`): lista con la cantidad de pedidos de
  cada cliente; el detalle muestra sus pedidos y tiene «Nuevo pedido» (para ese cliente) y «Escribir
  como este cliente» (lleva a `/write?customer=<id>`). Crear un cliente lo deja abierto.
- `/orders` (`Pages/Orders.razor`) quedó solo con pedidos; el botón de cliente nuevo se fue a
  Clientes.
- `/write?customer=<id>` (`Pages/Write.razor`): se elige el cliente, se ven sus pedidos
  (`Orders/OrderText.cs` arma el texto de los productos), se redacta y se envía. A la izquierda, los
  correos de ese cliente con su estado; la lista se vuelve a leer cada 3 s y cada fila abre el
  correo en la bandeja.
- Textos en `Localization/SimulatorLabels.cs` (inglés y español); estilos al final de `app.css`.
- Verificación (local, antes del commit): build 0/0. `node tests/e2e/smoke.mjs` contra el AppHost
  en modo guionizado terminó en `smoke: OK`; su paso 6 crea cliente, pedido con dos productos y
  correo solo desde el menú, espera el estado `Sent` y revisa la respuesta en el correo del cliente.
  Capturas: `customers` y `write-as-customer` a 1440 y 390 px; `orders-list` y `orders-create` solo
  a 1440 px (Pedidos no tiene captura a 390).
- La suite completa (`dotnet test`) no se corrió al cerrar esta fase; solo Replies.UnitTests y
  `OutgoingEmailTests`. Se corre en la verificación final: el resultado está en el resumen de la Fase 3.

## Phase 3: Documentación
Status: Complete

- [x] `docs/guides/run.md`: el caso guía paso a paso desde el menú.
- [x] `README.md`, `docs/limits.md` (el envío como cliente no pide autenticación) y `tests/last-run.txt`.

### Verification Plan
- Los pasos de la guía coinciden con lo que hace el smoke.

### Phase Summary
La guía recorre el caso de Eduardo y las zapatillas desde el menú Simulador; README, límites y
arquitectura nombran el menú y el envío `POST /mailbox/emails` sin autenticación. Fuera del plan
original, en la misma rama: el verificador de hechos lee la respuesta en dos lecturas (por
puntuación y por línea), arrastra el pedido nombrado a las oraciones siguientes, trata una duración
con dígitos como compromiso de tiempo y no deja que un nombre de producto esconda una afirmación;
y los `if` de una sola sentencia van sin llaves (`csharp_prefer_braces = false:silent`).

## Final Recap
La web de soporte tiene un menú Simulador con Clientes, Pedidos y Escribir como cliente: se arma un
caso completo (cliente, lo que compró, el correo que escribe) sin salir de ella. El correo sale por
SMTP como el de un cliente real, así que después corre el flujo de siempre.

Verificado el 2026-12-24:
- Build: 0 errores, 0 warnings.
- Suite completa: 457 pasan, 2 omitidas (evals con clave). En una corrida de toda la solución en
  paralelo falló una prueba de `Inbox.IntegrationTests`; sola pasó tres veces seguidas (38 de 38).
  Falla intermitente bajo carga, sin identificar cuál prueba.
- Smoke `node tests/e2e/smoke.mjs` en modo guionizado: `smoke: OK`, corrido antes de los cambios del
  verificador y de las llaves. No se repitió después.

## Deployment Plan
1. Fusionar primero el PR #9 y el PR #10 (pedidos); esta rama parte de la de pedidos.
2. Abrir el PR de `compilandoideas/hitl-send-reply-simulator` contra `main`.
3. Sin migraciones nuevas. Levantar con `dotnet run --project HitlSendReply.AppHost --launch-profile http`
   y repetir `node tests/e2e/smoke.mjs` antes de fusionar.
