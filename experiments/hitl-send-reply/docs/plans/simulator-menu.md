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
Status: Not started

- [ ] Contrato `SendCustomerEmailRequest` (From, Subject, Body) en `Contracts/Mailbox`.
- [ ] Inbox: `POST /mailbox/emails` valida el correo y lo envía por SMTP a soporte con `DemoMailer`
      (mismo camino que los correos sembrados; el poller lo recoge).
- [ ] Pruebas de la validación (remitente inválido, asunto con saltos de línea, cuerpo vacío o largo).
- [ ] `MailboxClient.SendAsync` en Web.Client.

### Verification Plan
- `dotnet build` con 0 errores y 0 warnings.
- `dotnet test tests/HitlSendReply.Inbox.IntegrationTests` pasa, con las pruebas nuevas.

### Phase Summary
_(write when phase completes)_

## Phase 2: Menú Simulador y sus tres pantallas
Status: Not started

- [ ] `SideBar`: sección "Simulador" con Clientes, Pedidos y Escribir como cliente; en teléfono, un
      icono por pantalla.
- [ ] Pantalla `/customers`: lista, detalle con sus pedidos, crear cliente, crear pedido para ese
      cliente, ir a escribir como ese cliente.
- [ ] Pantalla `/orders`: queda solo con pedidos (el botón de cliente nuevo se va a Clientes).
- [ ] Pantalla `/write`: elegir cliente, ver sus pedidos, redactar y enviar; lista de sus correos con
      el estado de cada uno y enlace a la bandeja.
- [ ] Textos en inglés y español (`SimulatorLabels`).

### Verification Plan
- `dotnet build` con 0 errores y 0 warnings; `dotnet test` completo sin fallas.
- Con el AppHost en modo guionizado: `node tests/e2e/smoke.mjs` termina en `smoke: OK`, incluido el
  paso nuevo (cliente, pedido y correo creados solo desde el menú Simulador, respuesta recibida).
- Capturas a 1440 y 390 px de las tres pantallas, revisadas.

### Phase Summary
_(write when phase completes)_

## Phase 3: Documentación
Status: Not started

- [ ] `docs/guides/run.md`: el caso guía paso a paso desde el menú.
- [ ] `README.md`, `docs/limits.md` (el envío como cliente no pide autenticación) y `tests/last-run.txt`.

### Verification Plan
- Los pasos de la guía coinciden con lo que hace el smoke.

### Phase Summary
_(write when phase completes)_

## Final Recap
_(write when all phases complete)_

## Deployment Plan
_(write when all phases complete)_
