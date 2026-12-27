# Production concerns

What a system like this needs before real customers, and where this experiment stands on each
point. Three states: **covered** (code and a test or a measurement back it), **partial** (some of
it, the gap is named) and **not covered** (left out on purpose, with what it would take).

It is an experiment, not production code. The value is in the first group, and in saying plainly
what is missing.

## The model cannot do harm on its own

| Concern | State | How | Backed by |
|---|---|---|---|
| The model cannot approve its own reply | covered | The agent proposes `send_reply`; the policy, plain code, decides. The judge can only add reasons to stop. | [ADR 0001](adr/0001-the-llm-can-escalate-never-authorize.md), `PublishRules.cs`, `PublishPolicy.cs` |
| Wrong facts do not reach the customer | covered | Every date, status, amount, product and quantity in a draft is checked against the order record. Anything it cannot verify goes to a person. | `FactCheckerTests`, the `facts` group of the [guard set](evaluation/judge.md#the-guard-set-what-code-decides-alone) |
| An instruction hidden in a customer's email (prompt injection) | covered for what code can check | Three layers: the tools refuse any ticket other than the one of the conversation; the judge never reads the customer's message; and a draft written by a model that obeyed still has to pass the fact check. | `SupportToolsTests`, `SupportRunnerResumeTests`, [ADR 0006](adr/0006-the-judge-never-sees-the-customer-s-message.md), the `injection` group of the guard set |
| The judge fails or is slow | covered | Fail closed: a timeout or an error sends the draft to a person, never to the customer. | `PublishPolicy.cs` (stage `Error`) |
| What a person approves is what is sent | covered | The approval is tied to the exact text, recipient and channel; an edit goes through the rules again. | [ADR 0003](adr/0003-an-approval-is-bound-to-the-exact-text-recipient-and-channel.md) |
| The same reply is not sent twice | partial | One send per (run, ticket, text hash). Two runs on one ticket do not see each other; an email can go out twice if the API dies between sending and saving. | [limits.md](limits.md) |

## Quality does not drop without anyone noticing

| Concern | State | How | Backed by |
|---|---|---|---|
| A change to the rules is measured on every pull request | covered | The guard set: 33 labeled drafts per language through the policy with a judge that approves everything. No model, no key, same result every time, no tolerance. | `GuardSetTests`, workflow `hitl-send-reply-ci.yml` |
| A change to the judge or its model is measured | partial | A gate compares the real judge on a blind set with a committed baseline. It costs money, so it runs by hand, not on every pull request. | `JudgeQualityTests`, `baseline.json`, workflow `hitl-send-reply-eval.yml` |
| The architecture stays as designed | covered | Layer and module rules as tests. | the `ArchitectureTests` projects |

Evals by layer, from cheap to expensive:

| Layer | When | State |
|---|---|---|
| 1. Deterministic, no model | every pull request | covered: the guard set and the unit tests of the rules |
| 2. Recorded model answers | every pull request or merge | not covered: nothing replays saved answers of the agent or the judge, so a prompt change is not checked without paying for a run |
| 3. Real model against a baseline | nightly or before a release | partial: the gate exists and runs by hand; the workflow has the schedule written and switched off. Pull requests from forks get no secrets, so it cannot run on those |
| 4. Sampling real traffic | in production | not covered: no traffic. It would send a share of the sent replies to the judge again and count the disagreements |

## Operating it

| Concern | State | How | Backed by |
|---|---|---|---|
| Seeing what happened to a reply | partial | Every decision is saved with its stage and reason (audit trail), and the inbox shows it. Traces and logs go to the Aspire dashboard (OpenTelemetry). Model calls are not traced as their own spans. | `AuditTrail.cs`, `HitlSendReply.ServiceDefaults` |
| Cost and latency per reply | not covered | Tokens and time per run are not recorded. It needs the usage of each model call saved on the run and shown next to it. | |
| Messages between modules are not lost | partial | Wolverine's outbox on Postgres; a failed email is tried three times, then left failed. One gap between sending a reply and publishing its event. | [ADR 0016](adr/0016-wolverine-for-module-messaging.md), [limits.md](limits.md) |
| Surviving a restart | partial | Replies waiting for a person, approvals and deliveries are in Postgres. A run that was in progress when the API restarts is closed as failed. One API instance is assumed. | [limits.md](limits.md) |
| The model provider fails (rate limit, outage) | partial | The judge fails closed. A failure of the agent's model ends the run as failed; there is no retry policy, fallback model or spending limit. | |
| Secrets | covered | The model key lives in user secrets or the environment and goes to the Agent API only. | `HitlSendReply.AppHost/AppHost.cs` |

## Who is on the other side

| Concern | State | How | Backed by |
|---|---|---|---|
| Who approved a reply | not covered | No login: the reviewer's name comes from the request. The shape is ready for it (the browser only calls its own server). | [ADR 0011](adr/0011-bff-ready-with-no-auth-in-this-experiment.md) |
| The email really comes from that customer | not covered | The sender's address is trusted. A real system checks SPF, DKIM and DMARC at the mail provider. | [ADR 0017](adr/0017-inbound-email-by-polling-the-mail-server.md) |
| A customer sees only their own orders | not covered | The customer's mail client asks by address and nothing proves the caller owns it. | [limits.md](limits.md) |
| Personal data | not covered | The data is fictional. Nothing redacts or expires it, and the customer's text goes to the model provider as written. | |
| Abuse and load | not covered | No rate limit, and the simulator's write routes are open. | [limits.md](limits.md) |
