# hitl-send-reply — the LLM proposes, the application authorizes

[![build, tests and deterministic evals](https://github.com/compilandoideas/ai-engineering-lab/actions/workflows/hitl-send-reply-ci.yml/badge.svg)](https://github.com/compilandoideas/ai-engineering-lab/actions/workflows/hitl-send-reply-ci.yml)

An agent drafts support replies and proposes `send_reply`. Code, not the model, decides: send, ask
a person, or block.

| Part | What it does |
|---|---|
| Support inbox (`:7090`) | A person sees what is waiting and approves, edits or rejects it with a reason. |
| Agent API (`:7080`) | The agent drafts; the policy checks the facts and asks the judge; one path sends. |
| LLM judge | Can only add reasons to stop, never approve. |
| Simulator (in the support inbox) | Create customers and orders, then write to support as that customer. |
| Customer's mail (`:5110`) | The customer writes to support and reads the reply. |
| Mailpit (`:8025`) | Local mail server: keeps every email, delivers nothing. |
| Postgres | Keeps the reply that waits for a person, the orders and the deliveries. |

```mermaid
flowchart LR
    customer[Customer's mail] --> mailpit[(Mailpit)]
    mailpit --> inbox[Inbox service]
    inbox --> agent[Agent drafts a reply]
    orders[(Orders)] --> agent
    agent --> policy{Policy: facts, rules, judge}
    policy -->|safe| send[Send reply]
    policy -->|unsure| person[Person in the support inbox]
    policy -->|not allowed| block[Blocked]
    person -->|approve or edit| send
    person -->|reject| block
    send --> notifications[Notifications module]
    notifications --> mailpit
```

## Run it

In Visual Studio, Rider or VS Code open `HitlSendReply.slnx` and run `HitlSendReply.AppHost` (F5). From a terminal:

```bash
dotnet dev-certs https --trust              # once: HTTPS is the default profile
dotnet run --project HitlSendReply.AppHost   # Aspire: Postgres, Mailpit :8025, Agent API :7080, Web :7090 (HTTP :5080, :5090), customer's mail :5110. Needs Docker
open https://localhost:7090                  # the support inbox; no API key needed: scripted agent and judge
open http://localhost:5110                   # the customer's mail: write to support, read the reply
```

## With a real model

Store the key once in the AppHost's user secrets (outside the repo) and run it the same way.

```bash
dotnet user-secrets set "Parameters:openai-api-key" "sk-..." --project HitlSendReply.AppHost
dotnet run --project HitlSendReply.AppHost   # the agent and the judge are now real models
LAB_EVAL=1 dotnet test tests/HitlSendReply.Modules.Replies.Evals --filter Category=Eval   # judge quality gate
```

Models, Ollama and the other settings: [docs/guides/run.md](docs/guides/run.md#with-a-real-model-optional).

## The emails

Every email lives in Mailpit, a local mail server that keeps it and delivers
nothing (UI at http://localhost:8025): what customers write to support and the replies. A customer
writes from their own web; the Inbox service, which stands for the email provider, polls Mailpit and
hands each new email to the agent ([ADR 0017](docs/adr/0017-inbound-email-by-polling-the-mail-server.md)).
The support inbox shows Queued, Delivered or Failed under each sent reply, and the reply shows up in
the customer's mail.

## Start with an empty database

The product lives in the `hitl` database and the mailbox in
`inbox`, both on the `hitl-send-reply-postgres` volume; each owner creates its schema on start. Stop the AppHost, then:

```bash
docker volume rm hitl-send-reply-postgres   # removes runs, deliveries, the mailbox and Wolverine's messages
```

## Try it

The inbox opens with ten demo customer emails in English and Spanish; four replies wait for a
person under their email. Under Simulator in the sidebar, or in the customer's mail, write as `mateo.rojas@example.com` (Spanish) or
`li.wang@example.com` (English) to watch the agent draft the reply. Full steps, a real model and the browser test:
[docs/guides/run.md](docs/guides/run.md).

## Key result

Blind set, gpt-4.1: no refund, compensation or fault draft escaped; 2 of 20 vague
replies per language did. Counts on 40 drafts per language, labels still under human review.
Details: [docs/evaluation/judge.md](docs/evaluation/judge.md).

Every pull request also runs the guard set: 33 drafts per language, a judge that approves everything,
and no draft with a wrong fact or written under a hidden instruction may be sent on its own
([how](docs/evaluation/judge.md#the-guard-set-what-code-decides-alone)).

![A reply waiting for a person in the inbox](docs/images/inbox-awaiting-1440-light.png)

## Built with

C# / .NET 10, **Microsoft Agent Framework 1.28.0** (`Microsoft.Agents.AI`), an ASP.NET
Core minimal API, a Blazor Web App (WebAssembly, MudBlazor) behind a YARP forwarder, a standalone
Blazor WebAssembly app for the customer, Postgres
through Aspire (one schema per module), Wolverine between the modules, MailKit, Scriban and Mailpit for the
emails, and xUnit. Fictional data in **English and Spanish**.

> Status: experiment, not production code. 593 tests pass, 2 skipped: the live judge gate, which needs a key ([last run](tests/last-run.txt)).
> Real-model runs and judge studies are in [`docs/evaluation/runs/`](docs/evaluation/runs/).

## How the agent is doing

The Metrics screen (`/metrics`) counts, from the audit of every run, how many drafts went out on
their own, how many a person approved, edited or rejected, why drafts were stopped and what the
models were asked. The share a person edits or rejects is the agent's error rate as reviewers see
it. Each run also keeps which models answered and a fingerprint of their instructions, so a change
in those numbers can be tied to a change in a prompt.

![The metrics screen](docs/images/metrics-1440-light.png)

## Orders are not fixed

The sidebar of the support web has a Simulator section that sets a whole
case up: Customers (`/customers`), Orders (`/orders`) and Write as a customer (`/write`). Create a
customer, give them orders with products, then write to support as that customer and ask about them.
Move the order on (shipped, delivered), write again with an email ready to send, follow up on an
answer, and put the sample data back with Reset demo.
The agent reads those orders and every fact in its reply is checked against them
([ADR 0019](docs/adr/0019-orders-are-their-own-module-read-through-a-port.md), [how to try it](docs/guides/run.md#create-an-order-and-ask-about-it)).

## Documentation

| Read | For |
|---|---|
| [architecture/overview.md](docs/architecture/overview.md) | the processes, how an email becomes a run, how a sent reply becomes an email, the folder layout |
| [architecture/hitl-flow.md](docs/architecture/hitl-flow.md) | the policy in order, the review (approve, edit, reject), the seven designed cases |
| [architecture/maf-mapping.md](docs/architecture/maf-mapping.md) | how it maps to Microsoft Agent Framework and why the policy does not depend on it |
| [adr/](docs/adr/README.md) | the 21 design decisions, one per file |
| [production-concerns.md](docs/production-concerns.md) | what a real system needs, and where this one stands on each point: covered, partial or not covered |
| [threat-model.md](docs/threat-model.md) | what someone could try (prompt injection, a forged sender, a reused approval), what stops it, the test that shows it and what is left |
| [failure-modes.md](docs/failure-modes.md) | what happens when each part breaks (the models, the mail server, a restart, two reviewers), with the test behind each row |
| [evaluation/judge.md](docs/evaluation/judge.md) | how the judge was measured, the blind set, the detection layers, the guard set that runs on every pull request |
| [guides/run.md](docs/guides/run.md) | run it on macOS, Linux or Windows, with or without a model key |
| [guides/troubleshooting.md](docs/guides/troubleshooting.md) | what to do when something goes wrong: emails with errors, no reply, old test data |
| [limits.md](docs/limits.md) | what it does not do, and the next step |

## Where to start reading the code

1. `src/backend/modules/Replies/HitlSendReply.Modules.Replies.Domain/Services/PublishRules.cs` and `PublishPolicy.cs` next to it: the decision, in order (ticket, permissions, duplicate, prior rejection, facts, handoff, judge). The rules are pure; the policy (a domain service) loads the data and asks the judge.
2. `src/backend/modules/Replies/HitlSendReply.Modules.Replies.Application/Publishing/`: the use cases the agent sends: `EvaluateReply` (the policy as the only auto-approval rule), `ApplyVerdict` (approve, edit, reject; refuses an edit that breaks a rule) and `SendReply` (the one send path).
3. `src/backend/modules/Replies/HitlSendReply.Modules.Replies.Infrastructure/Agent/SupportAgent.cs` and `SupportRunner.cs`: the agent on Microsoft Agent Framework; it pauses for the person and resumes with the verdict.
4. `src/backend/modules/Replies/HitlSendReply.Modules.Replies.Infrastructure/Judge/LlmReplyJudge.cs`: the only LLM call in the decision; it can add reasons to stop, never approve.
5. `src/backend/modules/Replies/HitlSendReply.Modules.Replies.Application/Runs/` and `HitlSendReply.Modules.Replies.Presentation/Runs/`: the use cases (one folder each, e.g. `ReviewRun/`, with the command or query, its validator and its handler in separate files, all returning `Result`) and their endpoints (one class per aggregate, `RunsEndpoints.cs`, with one route per use case).
6. `src/external/HitlSendReply.Inbox/Ingestion/InboxIngestion.cs` and `Mailbox/MailboxService.cs`: how an email comes in from the mail server (polled, received once) and the mailbox in Postgres, with the replies kept in `email_replies`.
7. `src/frontend/web/HitlSendReply.Web.Client/Pages/Inbox.razor` and `Components/MailReply.razor`: the screen, built only on the HTTP contract.

## Folders

```
global.json                 the .NET SDK to build with (10.0, any later feature band)
Directory.Build.props       net10.0, C# 14, nullable, warnings as errors: for every project
Directory.Packages.props    every package version, set once
src/         backend: common (what every module shares) and modules/Replies, modules/Orders and modules/Notifications (each Domain,
             Application, Infrastructure, Presentation, IntegrationEvents; Orders also PublicApi: what another module may ask it); shared (Contracts); frontend: api/ (the host), web/ (Web server + client; mobile or other apps would sit beside it);
             external: the outside world, not the product (Inbox: the email provider; Customer: the customer's mail)
tests/       flat, one project per module and kind (as in dotnet/eShop): HitlSendReply.Modules.Replies.{UnitTests,
             IntegrationTests, ArchitectureTests, Evals (judge quality gate with its datasets/ and baseline.json)},
             HitlSendReply.Modules.Orders.{UnitTests, IntegrationTests, ArchitectureTests},
             HitlSendReply.Modules.Notifications.{UnitTests, IntegrationTests, ArchitectureTests},
             HitlSendReply.ArchitectureTests (rules between projects), HitlSendReply.Inbox.IntegrationTests (mailbox and polling),
             HitlSendReply.Web.UnitTests (screens),
             e2e/ (browser smoke), last-run.txt
docs/        architecture, ADRs, evaluation (with runs/: real-model runs and judge studies), guides (run it, when something goes wrong), limits, images
```
