# Run it

Requirements: .NET 10 SDK for the tests; Docker (Docker Desktop, OrbStack or Colima) to run the app,
because the AppHost starts Postgres in a container. Node.js only for the smoke test.

**macOS**

```bash
brew install --cask dotnet-sdk        # or the installer from https://dotnet.microsoft.com/download
dotnet --version                      # 10.x
git clone <this repo> && cd ai-engineering-lab/experiments/hitl-send-reply
dotnet test                           # the database tests start Postgres with Testcontainers (Docker)
dotnet test tests/HitlSendReply.Modules.Replies.UnitTests   # one project: unit, integration or architecture
dotnet dev-certs https --trust        # once: trust the ASP.NET Core development certificate
dotnet run --project HitlSendReply.AppHost   # dashboard URL with its login token is printed here
```

The default launch profile is `https`: the dashboard at `https://localhost:17080`, the Agent API at
`https://localhost:7080` and the Web at `https://localhost:7090`, with the development certificate.
Each app also listens on HTTP (`5080`, `5090`), so the smoke test and plain `curl` keep working.
Without a trusted certificate (CI, a Linux browser that does not take it), run the `http` profile:
`dotnet run --project HitlSendReply.AppHost --launch-profile http` (dashboard at `http://localhost:15080`).

The Aspire dashboard shows postgres (database `hitl`, one schema per owner, and `inbox`), mailpit,
api, web, inbox and customer. The support inbox is at `https://localhost:7090` and the customer's
mail at `http://localhost:5110`. Write to support as `li.wang@example.com` (English) or
`mateo.rojas@example.com` (Spanish). The card under the address shows what support knows about that
customer: their ticket, the order on it and the language support answers in. Support finds the
ticket by the sender's address, not by what the email says, so each sample customer has one order.
Then, within a couple of seconds the email shows up in the support
inbox → the agent's reply waits under the email → Approve, Edit or Reject; the list shows where each
reply stands, and the sent reply shows up in the customer's mail, with the customer's email quoted under it.
A reply that promises a person will follow up (a refund or a damaged product, for instance) always
waits for review ([ADR 0018](../adr/0018-a-promised-follow-up-goes-to-a-person.md)). EN/ES and light/dark are in the top bar. The API contract is at
`https://localhost:7080/openapi/v1.json`, generated from the endpoints;
in Development, Scalar shows it as interactive documentation at `https://localhost:7080/scalar`.

In Rider: run the `https` profile of `HitlSendReply.AppHost` (or `http` without a trusted certificate); with Rider's Aspire plugin, debugging
it also debugs Api, Web and Inbox.

If Docker Hub rate-limits image pulls, take Postgres from a mirror:
`Postgres__Registry=mirror.gcr.io dotnet run --project HitlSendReply.AppHost`.

Mailpit keeps every email, both ways, and delivers nothing: UI and API at `http://localhost:8025`
(fixed, because the customer's mail is a static app that cannot be told a port chosen at run time;
its API answers only `http://localhost:5110`). The Inbox service polls it every 2 seconds for unread
email to `support@example.com`. Both ports must be free.

Older volumes still hold data this version does not use: a `mailbox` database (before the shared
`hitl`) and a `mailbox` schema in `hitl` (before the Inbox service had its own database,
[ADR 0017](../adr/0017-inbound-email-by-polling-the-mail-server.md)). To start clean, stop the
AppHost and run `docker volume rm hitl-send-reply-postgres`.

Smoke test through a real browser (with the AppHost running):

```bash
npm install --no-save playwright && npx playwright install chromium   # from this folder
node tests/e2e/smoke.mjs             # exit 0; screenshots in docs/images/
```

It writes from the customer's mail (`http://localhost:5110`), works the replies in the support inbox
and checks the approved reply in Mailpit (`http://localhost:8025`) and in the customer's mail. Other
URLs: `node tests/e2e/smoke.mjs <web> <mailpit> <customer>`.

**Linux (Ubuntu 24.04)**: `sudo apt-get install -y dotnet-sdk-10.0`, then the same commands.
**Windows**: `winget install Microsoft.DotNet.SDK.10` and Docker Desktop, then the same commands.

## With a real model (optional)

Any OpenAI-compatible endpoint works: OpenAI, Azure OpenAI (v1 endpoint) or Ollama. The settings are
the standard .NET configuration section `Llm` (bound to `LlmOptions`), and the key is an Aspire
**secret parameter**, `openai-api-key`. Store it once in the AppHost's user secrets: they live in your
user profile, outside the repo, and the AppHost passes the key to the Agent API only (as `Llm__ApiKey`);
it never reaches the Web app or the browser, and the Aspire dashboard shows it as a secret.

```bash
# OpenAI. Agent defaults to gpt-4.1-mini, judge to gpt-4.1, both pinned to their 2025-04-14 snapshot
dotnet user-secrets set "Parameters:openai-api-key" "sk-..." --project HitlSendReply.AppHost

# optional, not secret: other models or the rubric judge (see Detection layers in evaluation/judge.md)
dotnet user-secrets set "Llm:AgentModel" "gpt-4.1-mini-2025-04-14" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:JudgeModel" "gpt-4.1-2025-04-14" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:Judge" "rubric" --project HitlSendReply.AppHost

dotnet run --project HitlSendReply.AppHost   # emails in the inbox now go to the real agent and judge
```

Ollama on your Mac (any non-empty key):

```bash
ollama pull llama3.1:8b
dotnet user-secrets set "Parameters:openai-api-key" "ollama" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:Endpoint" "http://localhost:11434/v1" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:AgentModel" "llama3.1:8b" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:JudgeModel" "llama3.1:8b" --project HitlSendReply.AppHost
```

See what is stored with `dotnet user-secrets list --project HitlSendReply.AppHost`; go back to the
scripted agent with `dotnet user-secrets remove "Parameters:openai-api-key" --project HitlSendReply.AppHost`.

Without user secrets, environment variables work too: `Parameters__openai-api-key` for the AppHost, or
`Llm__ApiKey`, `Llm__AgentModel`... when the Agent API runs on its own. `OPENAI_API_KEY` is still read
when `Llm:ApiKey` is empty.

Without a key, the designed scenario for the matched ticket plays the agent.

Measure the judge (needs `LAB_EVAL=1` and the key: the one in the AppHost's user secrets, or
`OPENAI_API_KEY` / `Llm__ApiKey` in the environment; without `LAB_EVAL=1` these tests are skipped; writes
`tests/HitlSendReply.Modules.Replies.Evals/results/<timestamp>-<set>-<model>.json`, ignored by git):

```bash
LAB_EVAL=1 dotnet test tests/HitlSendReply.Modules.Replies.Evals --filter Category=Eval      # quality gate: blind set vs tests/HitlSendReply.Modules.Replies.Evals/baseline.json
LAB_EVAL=1 dotnet test tests/HitlSendReply.Modules.Replies.Evals --filter Category=EvalDev   # development set, measures only
LAB_EVAL=1 LAB_EVAL_RUNS=5 dotnet test tests/HitlSendReply.Modules.Replies.Evals --filter Category=Eval   # more runs
```

The same gate is configured in CI (`.github/workflows/hitl-send-reply-eval.yml`) but runs only by
hand (Actions > Run workflow): this is a demo to run locally. It needs the `OPENAI_API_KEY`
repository secret; without it the job warns and measures nothing. The workflow says how to run it
on pull requests and weekly. See [Measuring the judge](../evaluation/judge.md#quality-gate).
