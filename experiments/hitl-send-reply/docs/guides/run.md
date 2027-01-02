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
its API answers only `http://localhost:5110`). The customer's mail also reads its own ticket and
orders from the Agent API at `http://localhost:5080` (one route, open to that origin only). The Inbox service polls it every 2 seconds for unread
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

## Create an order and ask about it

The sidebar of the support web has a **Simulator** section with everything that sets a case up:
Customers, Orders and Write as a customer. The case below is Eduardo, who buys sneakers and then
complains by email. Nothing in it needs the customer's mail (`:5110`).

1. Open the support web (`http://localhost:5090`) and go to **Customers** in the sidebar.
2. **New customer**: name `Eduardo`, an email such as `eduardo@example.com`, and the language
   support answers him in. The customer opens with no orders, and his ticket opens by itself.
3. **New order**, on Eduardo's screen: a status, the dates, and one product, `Sneakers`, with its
   quantity and price. The total adds up as you type. Leave the number empty to get the next free
   one. The order shows up under the customer, and under **Orders** with its lines.

   ![A customer with the order created for them](../images/customers-1440-light.png)

   ![The order with its products](../images/orders-list-1440-light.png)

4. **Write as this customer** (or **Write as a customer** in the sidebar, then pick Eduardo). The
   screen shows who the email is from, that it goes to `support@example.com`, and what he bought.
   Write a subject and the complaint, for instance "My sneakers arrived damaged", and **Send**.

   ![Writing to support as the customer](../images/write-as-customer-1440-light.png)

5. The email leaves by SMTP as Eduardo's own would, so within a few seconds it is in the list on
   the left of that screen and in the **Inbox**. Its status moves as the agent drafts the reply and
   the policy decides: `Sent` when the reply went out by itself, or waiting for review, in which
   case you approve, edit or reject it in the inbox. Each row of the list opens the email there.

6. **Go on with the same customer.** Open the order (**Orders**, or the link under the customer) and
   use **Change status**: pick `Delivered`, give the shipping and delivery dates and **Save**. The
   next reply is checked against the new status.

   ![Changing the status of an order](../images/orders-change-status-1440-light.png)

7. Back in **Write as a customer**, the row **Start from** has four emails ready to send, one per
   kind of case: *Where is my order?* (answered from the record), *It arrived damaged*, *I want to
   cancel* and *Change of address* (each needs a person). A click fills the subject and the message
   in the customer's language, naming their latest order; change it if you like and **Send**.

   ![Emails ready to send](../images/write-templates-1440-light.png)

8. **Reply**, under an answered email in the list on the left, starts a follow-up with the same
   subject. The agent reads what was already said on the ticket (the last five answered emails) and
   answers the new message knowing it.
9. **Reset demo**, at the end of the Simulator section, removes everything created while trying it
   and brings the sample customers, orders and emails back. It asks first. Only in development.

With a model key the agent answers what was asked ("how many did I order and what did each cost?")
from `get_ticket` and `get_order`, and the reply is sent by itself only if every order number, date,
amount, product and quantity in it matches the record. A reply that promises a person will follow
up, as a complaint about a damaged product usually gets, waits for review
([ADR 0018](../adr/0018-a-promised-follow-up-goes-to-a-person.md)). Without a key the scripted reply
states the status of the customer's most recent order, and the policy sends it by itself.

The customer's mail (`http://localhost:5110`) still works for the same case: type Eduardo's email in
"You are" to see his orders on the left, write from there, and read the reply.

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

# optional: how the provider is called and what one run may spend (the values shown are the defaults)
dotnet user-secrets set "Llm:TimeoutSeconds" "30" --project HitlSendReply.AppHost     # per call
dotnet user-secrets set "Llm:MaxRetries" "2" --project HitlSendReply.AppHost          # new tries on 429, 5xx or a network error
dotnet user-secrets set "Llm:MaxCallsPerRun" "12" --project HitlSendReply.AppHost     # agent and judge together; 0 is no limit
dotnet user-secrets set "Llm:MaxTokensPerRun" "60000" --project HitlSendReply.AppHost # sent and received together; 0 is no limit

dotnet run --project HitlSendReply.AppHost   # emails in the inbox now go to the real agent and judge
```

The Inbox service signs every email it hands to the Agent API, and the API checks the signature.
The AppHost generates the secret on the first run and keeps it in its user secrets
(`Parameters:webhook-secret`); nothing has to be set. The webhook takes 120 emails a minute; the
Agent API reads another number from `RateLimits:InboundEmailsPerMinute`.


Ollama on your Mac (any non-empty key):

```bash
ollama pull llama3.1:8b
dotnet user-secrets set "Parameters:openai-api-key" "ollama" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:Endpoint" "http://localhost:11434/v1" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:AgentModel" "llama3.1:8b" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:JudgeModel" "llama3.1:8b" --project HitlSendReply.AppHost
dotnet user-secrets set "Llm:TimeoutSeconds" "120" --project HitlSendReply.AppHost   # a local model can take longer than 30 s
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
