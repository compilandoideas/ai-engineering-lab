# Production concerns

What a system like this needs before real customers, and where this experiment stands on each
point. Three states: **covered** (code and a test or a measurement back it), **partial** (some of
it, the gap is named) and **not covered** (left out on purpose, with what it would take).

Two companion pages look at the same system from the side of what goes wrong:
[threat-model.md](threat-model.md) (what someone could try, what stops it, what is left) and
[failure-modes.md](failure-modes.md) (what happens when each part breaks). Every row there names
the test that backs it.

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
| The same reply is not sent twice | partial | One send per (run, ticket, text hash), and an attempt claims its delivery before it talks to the mail server, so the same event handed over twice sends one email. Two cases remain: two runs on one ticket do not see each other, and a process that dies after the mail server took the email sends it again five minutes later, with the same `Message-ID`. | `ReplyDeliveryTests`, `DeliveryTests`, [limits.md](limits.md) |

## Quality does not drop without anyone noticing

| Concern | State | How | Backed by |
|---|---|---|---|
| A change to the rules is measured on every pull request | covered | The guard set: 33 labeled drafts per language through the policy with a judge that approves everything. No model, no key, same result every time, no tolerance. | `GuardSetTests`, workflow `hitl-send-reply-ci.yml` |
| A change to the judge or its model is measured | partial | A gate compares the real judge on a blind set with a committed baseline. It costs money, so it runs by hand, not on every pull request. | `JudgeQualityTests`, `baseline.json`, workflow `hitl-send-reply-eval.yml` |
| The architecture stays as designed | covered | Layer and module rules as tests. A module references another only through its `PublicApi` (what it can be asked) and its `IntegrationEvents` (what it tells). | the `ArchitectureTests` projects, [ADR 0020](adr/0020-a-module-is-asked-through-its-public-api-project.md) |

Evals by layer, from cheap to expensive:

| Layer | When | State |
|---|---|---|
| 1. Deterministic, no model | every pull request | covered: the guard set and the unit tests of the rules |
| 2. Recorded model answers | every pull request or merge | not covered: nothing replays saved answers of the agent or the judge, so a prompt change is not checked without paying for a run |
| 3. Real model against a baseline | nightly or before a release | partial: the gate exists and runs by hand; the workflow has the schedule written and switched off. Pull requests from forks get no secrets, so it cannot run on those |
| 4. Real traffic | in production | partial: the metrics screen counts, from the audit, how many drafts went out alone and how many a person edited or rejected (the agent's error rate as reviewers see it), and why drafts were stopped. Not there: sending a share of the sent replies to the judge again and counting the disagreements |

## Operating it

| Concern | State | How | Backed by |
|---|---|---|---|
| Seeing what happened to a reply | covered | Every decision is saved with its stage and reason (audit trail), and the inbox shows it. Each command, each query and each call to a model is a span in the Aspire dashboard (OpenTelemetry), with how it ended and no text of the conversation. | `AuditTrail.cs`, `TracingDecorator.cs`, `MeteredChatClient.cs`, `HitlSendReply.ServiceDefaults` |
| Cost and latency per reply | partial | Each run keeps how many calls it made to the models (agent and judge), the tokens sent and received and the time waiting for them; the inbox shows it under the audit trail and the metrics screen adds the runs up. A run has a budget of calls and tokens: past it the next call is refused. Not there: the price in money (it depends on the model and changes) and a limit per day or per customer. | `MeteredChatClientTests`, `RunUsageStoreTests`, `ModelBudgetTests` |
| Which prompt and which model wrote a reply | covered | Each run keeps the model of the agent, the model of the judge and a fingerprint of the instructions both were given; the inbox shows it. Editing a prompt changes the fingerprint, so a change in the numbers can be tied to a change in the prompt. | `PromptVersionTests`, `RunUsageStoreTests` |
| Messages between modules are not lost | partial | Wolverine's outbox on Postgres; a failed email is tried three times, then left failed. One gap between sending a reply and publishing its event. | [ADR 0016](adr/0016-wolverine-for-module-messaging.md), [limits.md](limits.md) |
| Two people change the same thing at once | covered | Runs, orders, customers and deliveries carry the version of the row they were read from (Postgres `xmin`). The second save is refused as a conflict (409); nothing is written over. | `RunConcurrencyTests`, `OrdersApiTests`, [limits.md](limits.md) |
| Surviving a restart | partial | Replies waiting for a person, approvals and deliveries are in Postgres. A run that was in progress when the API restarts is closed as failed. One API instance is assumed. | [limits.md](limits.md) |
| The model provider fails (rate limit, outage) | partial | Each call has a time limit and a set number of new tries with backoff. After that the judge fails closed and the agent's run ends as failed, keeping what it had already sent. A run cannot spend past its budget. Not there: a fallback model or a second provider. | `ModelBudgetTests`, `RunBudgetTests`, [failure-modes.md](failure-modes.md) |
| Knowing a dependency is down | covered | `/health` on the Agent API and the Inbox service checks each database and the mail server and names the one that fails; a database down answers 503, the mail server down answers degraded. Aspire waits on it before it starts what depends on that service. | `HealthTests`, [troubleshooting.md](guides/troubleshooting.md) |
| Secrets | covered | The model key lives in user secrets or the environment and goes to the Agent API only. | `HitlSendReply.AppHost/AppHost.cs` |

## Who is on the other side

| Concern | State | How | Backed by |
|---|---|---|---|
| Who approved a reply | partial | Every decision is recorded with the reviewer's name, picked from a list of demo reviewers. It is declared, not proven: there is no login, so whoever reaches the API can send any name. The shape is ready for one (the browser only calls its own server). | `An_edit_sends_the_reviewers_text_and_names_the_reviewer`, [ADR 0011](adr/0011-bff-ready-with-no-auth-in-this-experiment.md) |
| The email really comes from that customer | not covered | The sender's address is trusted. A real system checks SPF, DKIM and DMARC at the mail provider. | [ADR 0017](adr/0017-inbound-email-by-polling-the-mail-server.md) |
| A customer sees only their own orders | not covered | The customer's mail client asks by address and nothing proves the caller owns it. | [limits.md](limits.md) |
| Personal data | partial | Logs and traces never carry the customer's text: a command is logged by its name and a call to a model by its token counts. Not there: nothing redacts or expires what is stored, and the customer's text goes to the model provider as written. The data is fictional. | [threat-model.md](threat-model.md#personal-data) |
| Known vulnerabilities in dependencies and code | partial | Dependabot proposes updates of the NuGet packages and the GitHub Actions every week; CodeQL analyzes the C# code on every pull request. The GitHub Actions are pinned by commit, not by tag. Nobody audited a dependency by hand. | `.github/dependabot.yml`, `.github/workflows/codeql.yml` |
| Abuse and load | partial | The inbound webhook is signed, takes a set number of emails a minute and a set size; sending as a customer is limited too. The limits are one for all callers, and the simulator's write routes are open. | [threat-model.md](threat-model.md), [limits.md](limits.md) |
| Browser and transport hardening | partial | Security headers and a content security policy on every answer; HTTPS redirect and HSTS outside Development. No sign-in, and the Web's policy still allows inline scripts. | [threat-model.md](threat-model.md) |
