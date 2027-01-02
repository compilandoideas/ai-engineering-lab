# Confianza y evidencia

Que quien revise el repo vea qué puede fallar, cómo está probado y qué se dejó fuera a propósito,
sin convertir el experimento en un sistema de producción. Seis mejoras acotadas sobre lo que ya
existe: modelo de amenazas, modos de falla enlazados a pruebas, procedencia de cada ejecución
(modelo y versión del prompt), límites ante el proveedor del modelo, métricas de revisión y
cadena de suministro.

Fuera de alcance: login real (sigue el ADR 0011), precios en dinero, respuestas grabadas del
modelo, smoke en CI, panel "Try this" y GIF (quedan en `reference-for-production-concerns.md`).

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

Reglas del repo: código y documentación del experimento en inglés; planes y commits en español.
C#: records con un parámetro por línea, sin llaves en `if` de una sentencia, línea en blanco
entre pasos. Commits y push solo cuando el usuario lo pida. Los conteos de pruebas salen de los
`.trx`, no de la consola.

## Phase 1: Procedencia de cada ejecución
Status: Complete

- [x] `PromptVersion` en `Replies.Infrastructure`: huella corta (SHA-256, 12 hex) de las
      instrucciones del agente y del juez en uso (`SupportAgent.Instructions`,
      `LlmReplyJudge.Instructions` o las de `RubricReplyJudge`).
- [x] `Run` guarda `AgentModel`, `JudgeModel` y `PromptVersion` (vacíos en un caso diseñado);
      `RunSession` los lleva y `Run.Start` los recibe.
- [x] Migración de `RepliesDbContext` con las tres columnas (texto, por defecto vacío).
- [x] `RunDto` expone `Provenance` (modelo del agente, modelo del juez, versión del prompt) y la
      bandeja lo muestra junto al uso del modelo.
- [x] Pruebas: la huella cambia cuando cambia una instrucción y es estable si no; una ejecución
      en vivo guarda sus tres valores; un caso diseñado los deja vacíos.

### Verification Plan
- `dotnet build HitlSendReply.slnx` sin errores ni advertencias.
- `dotnet ef migrations has-pending-model-changes --context RepliesDbContext` desde
  `Replies.Infrastructure`: sin cambios pendientes.
- `dotnet test tests/HitlSendReply.Modules.Replies.UnitTests` y `...Replies.IntegrationTests`: 0 fallas.

### Phase Summary
Hecho. `RunProvenance` (dominio) y `PromptVersion` (infraestructura: SHA-256 de las instrucciones del
agente y del juez en uso, 12 hex, fines de línea normalizados). `Run` guarda `AgentModel`,
`JudgeModel` y `PromptVersion`; `LlmSettings.Provenance` los arma y `RunSession` los lleva hasta
`Run.Start`. Migración `AddRunProvenance` (tres columnas de texto, por defecto vacío). `RunDto.Provenance`
y una línea en la bandeja bajo el uso del modelo (`data-testid="provenance"`), solo en ejecuciones en vivo.
Verificado: build sin advertencias, sin cambios pendientes en el modelo, `PromptVersionTests` (7) y
`Which_models_answered_and_under_which_prompt_is_read_back_as_it_was_saved` en verde.

## Phase 2: Límites ante el proveedor del modelo
Status: Complete

- [x] `LlmOptions`: `TimeoutSeconds` (30), `MaxRetries` (2), `MaxCallsPerRun` (12) y
      `MaxTokensPerRun` (60000); `LlmSettings.CreateChatClient` fija `NetworkTimeout` y
      `RetryPolicy` del cliente de OpenAI con esos valores en vez de los implícitos.
- [x] `ModelUsageMeter` con presupuesto: `MeteredChatClient` rechaza la llamada con
      `ModelBudgetExceededException` cuando la ejecución ya gastó sus llamadas o sus tokens.
- [x] Efecto probado: el juez sin presupuesto cae en fail closed (el borrador va a una persona);
      el agente sin presupuesto termina la ejecución como fallida con el motivo visible.
- [x] Pruebas unitarias de presupuesto y de que el cliente se crea con el timeout y los reintentos.

### Verification Plan
- `dotnet test tests/HitlSendReply.Modules.Replies.UnitTests`: 0 fallas, pruebas nuevas incluidas.

### Phase Summary
Hecho. `LlmOptions`/`LlmSettings`: `TimeoutSeconds` 30, `MaxRetries` 2, `MaxCallsPerRun` 12,
`MaxTokensPerRun` 60000; `ClientOptions()` fija `NetworkTimeout` y `ClientRetryPolicy` del cliente de
OpenAI. `ModelBudget` y `ModelUsageMeter.EnsureWithinBudget()`: `MeteredChatClient` rechaza la llamada
con `ModelBudgetExceededException` antes de llegar al proveedor. El juez sin presupuesto cae en fail
closed por el `catch` que ya tenía `PublishPolicy`; el agente sin presupuesto termina la ejecución como fallida.

Hallazgo al probarlo: si el agente fallaba justo después de que una respuesta saliera sola, la
respuesta quedaba en `sent_replies` pero la ejecución no la registraba y no se publicaba el evento, así
que el correo no salía. Corregido en el inicio de la ejecución: `Run.Fail(error, sent)` registra lo ya
enviado y levanta `ReplySent` (`ActiveRun.StartInBackground`). El mismo caso durante la reanudación de
una revisión NO está corregido; queda en `limits.md` y `failure-modes.md`.
Verificado: `ModelBudgetTests` (9) y `RunBudgetTests` (2) en verde.

## Phase 3: Métricas de revisión
Status: Complete

- [x] `GetReviewMetricsQuery` en `Replies.Application`: desde la auditoría y las ejecuciones,
      borradores decididos, enviados solos, aprobados tal cual, editados, rechazados, mediana
      del tiempo hasta la revisión, y totales de llamadas y tokens.
- [x] `GET /api/metrics/review` con su contrato en `HitlSendReply.Contracts`.
- [x] Página "Metrics" en la web (menú lateral) con las tarjetas de esas cifras.
- [x] Revisor simulado: selector "Reviewing as" con tres revisores de demo en lugar de la
      constante `reviewer@example.com`; el nombre elegido queda en la auditoría. ADR 0011
      actualizado: sigue sin login, la identidad es declarada, no probada.
- [x] Pruebas: el cálculo de las métricas (unitaria) y el endpoint contra Postgres (integración).

### Verification Plan
- `dotnet test` de Replies (unitarias e integración) y `HitlSendReply.Web.Tests`: 0 fallas.
- AppHost en modo guionado y `node tests/e2e/smoke.mjs`: `smoke: OK`; `GET /api/metrics/review`
  responde 200 con cifras mayores que cero después del smoke.

### Phase Summary
Hecho. Puerto `IReviewRecords` (eventos de auditoría de todas las ejecuciones y totales), cálculo puro
en `ReviewMetrics.From`, `GetReviewMetricsQuery`, `GET /api/metrics/review`, contrato `ReviewMetricsDto`.
"Esperando a una persona" se lee de las ejecuciones abiertas, no de la auditoría: una ejecución cerrada
por un reinicio deja decisiones que nadie puede revisar. Web: página `/metrics` (menú lateral, también
en el teléfono: el smoke ahora espera cuatro iconos) y selector "Reviewing as" con tres revisores de
demo (`ReviewerSession`); el elegido queda como actor en la auditoría. ADR 0011 con la sección
"What stands in for it".
Verificado: `ReviewMetricsTests` unitarias (9) e integración (2), `ReviewerSessionTests` (5); AppHost en
modo guionado, `smoke: OK` con el paso de métricas; en el navegador, una aprobación como
`camila.rojas@example.com` quedó así en la auditoría de la ejecución.

## Phase 4: Documentos de amenazas y de fallas
Status: Complete

- [x] `docs/threat-model.md`: qué se protege, fronteras de confianza, y por amenaza: mitigación,
      prueba que la respalda y riesgo que queda. Incluye inyección de prompt, id de ticket
      ajeno, remitente falsificado, datos de otro cliente, aprobación reutilizada, datos
      personales hacia el proveedor y hacia logs y trazas.
- [x] `docs/failure-modes.md`: tabla "qué pasa si…" (modelo, juez, base de datos, SMTP, dos
      revisores, proceso muerto a mitad de envío, evento duplicado, reinicio) con lo que hace el
      sistema y la prueba que lo demuestra. Cada prueba citada debe existir.
- [x] Prueba que respalda la afirmación de datos personales: los spans del modelo y los logs de
      comandos no llevan el texto del cliente.
- [x] `production-concerns.md`, `limits.md`, README e índice de ADR enlazan lo nuevo y reflejan
      las fases 1 a 3.

### Verification Plan
- Script que extrae cada nombre de prueba o archivo citado en los dos documentos y lo busca en
  el repo: 0 sin encontrar.

### Phase Summary
Hecho. `docs/threat-model.md` (11 amenazas con mitigación, prueba y riesgo restante, más datos
personales) y `docs/failure-modes.md` (modelos, personas, mensajes y correo, proceso, y lo no
manejado). No hizo falta una prueba nueva para datos personales: ya existían
`The_span_names_the_model_and_its_role_and_carries_no_text_of_the_conversation` y
`A_command_that_fails_carries_the_error_code_and_not_its_description`. `production-concerns.md`
(filas nuevas de procedencia y de vulnerabilidades; costo, proveedor, quién aprobó, datos personales y
capa 4 de evals actualizadas), `limits.md`, `guides/run.md` y README enlazan lo nuevo.
Verificado: script que busca en `tests/` cada prueba citada en los dos documentos y cada enlace: 0 sin encontrar.

## Phase 5: Cadena de suministro y cierre
Status: Complete

- [x] `.github/dependabot.yml`: NuGet del experimento y GitHub Actions, semanal, agrupado.
- [x] `.github/workflows/codeql.yml`: C#, en pull requests y semanal.
- [x] Suite completa con `.trx`; `tests/last-run.txt` y el conteo del README regenerados.
- [x] Commit, push y PR cuando el usuario lo pida; CI verde en ese PR.

### Verification Plan
- `dotnet build HitlSendReply.slnx` sin advertencias; suite completa: 0 fallas.
- `gh pr checks` del PR: todo en verde.

### Phase Summary
Hecho salvo el commit. `.github/dependabot.yml` (NuGet del experimento y GitHub Actions, semanal,
agrupado) y `.github/workflows/codeql.yml` (C#, `build-mode: none`, en PR, en `main` y semanal). CodeQL
y Dependabot no se han ejecutado todavía: corren en GitHub recién cuando esto esté en un PR.
Suite completa desde los `.trx`: 568 pasan, 2 omitidas, 0 fallan. `tests/last-run.txt` y el README al día.
Commit `8f34234` en la rama `compilandoideas/hitl-send-reply-trust`, PR #15 contra `main`. En ese PR
pasaron `build-and-test`, `analyze` (CodeQL) y `CodeQL`.

## Phase 6: Casos de borde en la cadena
Status: In progress

- [x] Falla del agente después del veredicto de una persona: `ReviewRunCommandHandler` termina la
      ejecución como fallida, registra lo ya enviado (`ActiveRun.FailAsync`, compartido con el inicio)
      y responde 409 `Runs.ResumeFailed`. `Run.Fail` vacía las revisiones pendientes.
- [x] La reanudación no se cancela si el revisor cierra la página: desde que se toma el veredicto
      se usa `CancellationToken.None`.
- [x] Guardado al iniciar: tres intentos (`ActiveRun.SettleAttempts`); una falla después de que el
      agente partió también deja la ejecución como fallida en vez de "iniciando".
- [x] Reinicio: `CloseInterruptedRunsAsync` (servicio `InterruptedRuns`, al arrancar el host) cierra
      las ejecuciones abiertas y registra las respuestas que el proceso anterior envió sin alcanzar
      a guardar, por el outbox. `PrepareRepliesDatabaseAsync` libera los correos reclamados y nunca
      registrados.
- [x] Id de ticket escrito por el modelo en minúsculas o con espacios: `ReplyGate`, `SupportRunner`
      y `SupportTools` usan el id propio de la ejecución una vez que coincide.
- [x] Rondas agotadas con un borrador sin responder: la ejecución dice que se detuvo.
- [x] Tamaños: el agente lee hasta 20.000 caracteres de un correo (con marca de corte); id del
      correo 200, remitente 320, revisor 200, motivo 2.000, texto editado 10.000.
- [x] `failure-modes.md`, `limits.md` y `threat-model.md` al día; `tests/last-run.txt` y README (585).
- [x] Commit `f0108b1`; el PR #15 se fusionó antes de que llegara, así que va en el PR #17.
- [x] Hallazgo de la revisión de seguridad: la ejecución guarda una frase fija por tipo de falla
      (`RunFailure.Describe`), nunca el mensaje de la excepción; el detalle queda en el log.
- [x] Commit `62836b5` de esa corrección, en el PR #17.
- [x] Revisión contra OWASP Top 10 (2025) y sus cinco correcciones: cabeceras de seguridad y
      política de contenido en API, Web e Inbox (`UseSecurityHeaders`), HTTPS y HSTS fuera de
      desarrollo; límite de frecuencia en el webhook (120 por minuto) y en "escribir como cliente"
      (30); tamaño máximo del cuerpo del webhook; firma HMAC del webhook con secreto generado por el
      AppHost (`WebhookSignature`, `InboundWebhook`); frase fija en el Inbox cuando no alcanza al
      API; acciones de GitHub fijadas por commit.
- [ ] CI verde en el PR #17 con estos commits.

### Verification Plan
- `dotnet build HitlSendReply.slnx` sin advertencias; suite completa desde los `.trx`: 0 fallas.
- `node tests/e2e/smoke.mjs` con el AppHost levantado: `smoke: OK`.
- `gh pr checks 15`: todo en verde después del push.

### Phase Summary
Hecho salvo el commit. Pruebas nuevas: `Runs/RunResumeFailureTests.cs` (5), tres casos de id de
ticket y uno de rondas en `SupportRunnerResumeTests`, corte y tamaños en `InboundEmailTests`,
tamaños de la revisión en `RunsApiTests`, dos pruebas de arranque en `PostgresStoreTests` y una de
dominio en `RunTests`. Build sin advertencias; 585 pasan, 2 omitidas, 0 fallan; `smoke: OK`.
Sigue sin cubrir: nadie reintenta una ejecución fallida, y un guardado que falla después de una
revisión deja la respuesta sin registrar hasta el próximo arranque (ambos en `failure-modes.md`).

## Final Recap
_(write when all phases complete: summary of the entire piece of work)_

## Deployment Plan
_(write when all phases complete: step-by-step deployment instructions)_
