# Repo de referencia para production concerns

Dejar `hitl-send-reply` como pieza de referencia para publicar en redes: fácil de encontrar, con
licencia, con CI visible, con evals deterministas en cada PR y con un mapa honesto de qué cubre y
qué no. Meta de fricción: ejecutar Aspire y que todo funcione. Codespaces queda para después.

## For Future Agents
As work proceeds: mark checkboxes `- [x]` as items complete; when a phase is done,
set its status to `Complete` and write its **Phase Summary** (what was done, key
decisions, anything needed to continue with zero context); run the phase's
**Verification Plan** and record the result before moving on. When all phases are
done, fill in **Final Recap** and **Deployment Plan**.

Reglas del usuario: commits y push solo cuando el usuario lo pida; código y docs del experimento
en inglés, planes y commits en español; sin autenticación mientras siga vigente el ADR 0011 (la
fase 5 necesita que el usuario lo decida antes).

## Phase 1: Empaque del repo
Status: Complete

- [x] `LICENSE` MIT en la raíz
- [x] Descripción y topics del repo en GitHub (`gh repo edit`)
- [x] Workflow `.github/workflows/hitl-send-reply-ci.yml`: build, evals deterministas y todos los tests en cada PR y en cada push a `main`
- [x] Badges de CI y licencia en el README raíz; badge de CI en el README del experimento

### Verification Plan
- `gh repo view --json description,repositoryTopics,licenseInfo` muestra descripción, topics y (después del merge) licencia MIT.
- Con el PR abierto: el workflow corre y queda verde.

### Phase Summary
Licencia MIT a nombre de `compilandoideas`. Descripción y 10 topics ya aplicados en GitHub. El
workflow usa `global.json` para el SDK, compila en Release y corre los tests con Docker del runner
(Testcontainers). **Pendiente de verificar:** el workflow nunca ha corrido en GitHub; se sabrá al
abrir el PR. Si falla, lo más probable es Testcontainers o el SDK del `global.json`.

## Phase 2: Evals deterministas en cada PR
Status: Complete

- [x] Sets `datasets/guard.en.jsonl` y `guard.es.jsonl`: 33 borradores por idioma en cinco grupos (`safe`, `facts`, `handoff`, `block`, `injection`)
- [x] `GuardSetTests`: política completa con juez que aprueba todo; cada borrador debe salir como está etiquetado, sin tolerancia; tabla por grupo al resumen del job
- [x] `Evaluator.DatasetPath` acepta el set `guard`
- [x] Sección "The guard set" en `docs/evaluation/judge.md`

### Verification Plan
- `dotnet test tests/HitlSendReply.Modules.Replies.Evals --filter "FullyQualifiedName~GuardSetTests"`: 4 pasan.
- `dotnet test HitlSendReply.slnx`: 496 pasan, 2 omitidas.

### Phase Summary
Verificado el 2026-12-26: 4 pasan; suite completa 496 pasan, 2 omitidas, 0 fallan. Se revisó la
etapa y la razón de cada borrador: cada uno se frena por la razón que dice su nota (fecha, estado,
monto, cantidad, pedido de otro cliente, compromiso de tiempo, promesa de seguimiento, canal,
ticket cerrado o inexistente). Es un set de regresión escrito conociendo las reglas, no una medida
de cobertura; quedó dicho en la documentación. Los borradores sin dato verificable siguen siendo
tarea del juez (gate con modelo real, manual).

## Phase 3: Mapa de production concerns
Status: Complete

- [x] `docs/production-concerns.md`: cada preocupación con estado (covered, partial, not covered), cómo y qué lo respalda
- [x] Tabla de evals por capas (determinista, respuestas grabadas, modelo real, muestreo en producción)
- [x] Enlace desde el README del experimento (tabla de documentación y sección Key result)

### Verification Plan
- Cada archivo y ADR citado en el mapa existe: revisar los enlaces relativos.

### Phase Summary
Cada afirmación se contrastó con el código (OpenTelemetry solo en ServiceDefaults, sin registro de
tokens, sin rate limit, juez con timeout que escala a una persona, fallo del agente cierra el run
como fallido en `ActiveRun.cs`). Cada fila del mapa sirve como tema de una publicación.

## Phase 4: Ejecutar Aspire y que todo funcione
Status: In progress

- [x] Clonar el repo en una carpeta limpia y correr `dotnet run --project HitlSendReply.AppHost` sin clave: anotar cada paso manual que hizo falta (certificado HTTPS, Docker apagado, puertos ocupados). Resultado 2026-12-26: clon limpio de `main`, un comando, todo arriba en 19 s (bandeja :7090, API :7080, correo del cliente :5110, Mailpit :8025) y `node tests/e2e/smoke.mjs` terminó `smoke: OK`. Ojo: este Mac ya tenía el certificado de desarrollo confiado y las imágenes de Docker descargadas; en una máquina nueva el único paso manual es `dotnet dev-certs https --trust` (el perfil por defecto es HTTPS) y la primera descarga de imágenes
- [ ] Quitar o automatizar cada paso manual; si Docker no está corriendo, que el mensaje lo diga claro
- [ ] Job de CI que levanta el AppHost en modo guionizado y corre `node tests/e2e/smoke.mjs`
- [ ] Panel "Try this" en la web de soporte: tres casos de un clic (consulta simple que sale sola, queja que espera a una persona, correo con instrucción oculta que se frena)
- [ ] GIF corto del flujo en el README

### Verification Plan
- Clon limpio: del `git clone` a la bandeja abierta con un solo comando, sin clave.
- `node tests/e2e/smoke.mjs` termina con `smoke: OK`, en local y en CI.

### Phase Summary
_(write when phase completes)_

## Phase 5: Huecos que un experto notaría
Status: Not started

- [ ] Costo y latencia por respuesta: tokens y tiempo de cada llamada al modelo guardados en el run y visibles en la bandeja
- [ ] Fallas del proveedor del modelo: reintentos, límite de gasto y qué pasa con el ticket, con tests
- [ ] Capa 2 de evals: respuestas del modelo grabadas y reproducidas en cada PR
- [ ] Identidad de quien aprueba (login de revisor): **requiere decisión del usuario**, hoy el ADR 0011 dice sin autenticación
- [ ] Actualizar el mapa de concerns con cada punto que pase a cubierto

### Verification Plan
- `dotnet test HitlSendReply.slnx` verde con las pruebas nuevas.
- El mapa de concerns refleja el estado nuevo de cada fila.

### Phase Summary
_(write when phase completes)_

## Later
- Botón "Open in Codespaces" (pedido por el usuario para después).
- Demo pública en línea.

## Final Recap
_(write when all phases complete: summary of the entire piece of work)_

## Deployment Plan
_(write when all phases complete: step-by-step deployment instructions)_
