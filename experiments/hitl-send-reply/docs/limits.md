# Limits and next step

## Limitations

- **Value check, not meaning check** (see below). The fact checker confirms that a stated date exists in the
  record, not that it is attached to the right field ("shipped on" vs "arrives on").
- **Several orders, one reply.** Each sentence is checked against the orders it names. A sentence
  that names none is read as about the orders named by the nearest sentence before it; when nothing
  before it names one, the orders the reply names anywhere, or all of the customer's when it names
  none. A sentence ends at ". ; ! ?", and the reply is read a second time with every line break as
  an end too, so a list with one order per line and no punctuation is checked line by line; an
  issue found in either reading escalates. What still passes: "your order has shipped", with no
  order id anywhere, if any order has; a sentence (or a line) that names two orders ("#A-1 was
  delivered, #A-2 is being prepared") is checked against both together, so swapped claims inside
  it pass; and a sentence that means an order other than the last one named ("the other one has
  shipped") passes when it happens to be true of the last one named. The agent is told to name the
  order; the checker cannot tell which one was meant beyond that.
- **Products by exact name.** "2 Spare ear cushions" is checked (product and quantity); "two
  cushions" or a product the customer never bought, written without a number, is not recognized and
  is left to the judge. A product whose name has no letters ("2024"), is a time unit ("Days") or
  reads as a claim escalates whenever the reply writes it, and so does a time, status or follow-up
  claim written with the words or the quantity of a product ("by Friday" when a product is called
  "Friday"). Only those claims are looked for: a product called "Refund" is taken out of the
  text as a verified product, and what the sentence then says with it is left to the judge.
- **Time commitments by a fixed list.** A duration written with digits ("5 days", "3 días hábiles")
  and the listed phrases ("tomorrow", "within...", "in two days", "by Friday") escalate. One written
  another way ("five working days" with no "in" before it, "a fortnight", "before the weekend" in
  English) is not recognized and is left to the judge. The follow-up promises are a fixed list too.
- **An order's status changes, its history is not kept.** The order screen moves an order to another
  status with its dates, under the rules of a new order; any status can follow any other, and what
  it was before is not recorded. Products and number never change. A customer created before the Replies module listened for new customers has
  no ticket (nothing fills them in afterwards).
- **A customer's orders are readable by address.** The customer's mail client asks the API for the
  ticket and orders of the address typed in it (`GET /api/tickets/by-address`), and nothing proves
  the caller owns that address: no route in the experiment has authentication
  ([ADR 0011](adr/0011-bff-ready-with-no-auth-in-this-experiment.md)). A real system would sign the
  customer in, or email them a signed, short-lived link, and take the address from that.
- **Conservative extraction.** Negation is recognized only right before the status phrase
  ("has not been shipped", "aún no ha sido enviado"); a negation further away is not, and the
  draft escalates. That is a false positive by design.
- **Two languages only** (English, Spanish), chosen per ticket. In a Spanish ticket `$1,500` reads as
  1.5 and escalates; mixed formats are treated conservatively.
- **An edit skips the judge.** The reviewer's own version passes the deterministic rules again but
  no model reads it: the reviewer answers for it.
- **The judge can be wrong both ways.** A false negative only ships if every verifiable check also
  passed.
- **What is saved and what is not.** Runs, approvals, rejections, audit and sent replies are saved
  in Postgres (schema `replies`); the Notifications module emails each sent reply over SMTP (Mailpit
  in Aspire, which keeps every email and delivers none) and keeps its deliveries in schema
  `notifications` ([ADR 0015](adr/0015-postgres-schema-per-module.md)). What a process holds while it
  drives a run (the agent session, the paused agent run, the run's gate) stays in the API's memory:
  a run still open when the API restarts is closed as failed, and one API instance is assumed. No
  auth (see decision 11). Not production code.
- **Everything counts per run.** Idempotency is (run, ticket, text hash): the same text is sent once
  per run, and a duplicate or a prior rejection is looked up within the run. Two runs on the same
  ticket do not see each other's replies; counting per ticket across runs is not done.
- **A reply is recorded before it is published.** The reply gateway writes `sent_replies` when the
  agent's send goes through; `ReplySentIntegrationEvent` leaves with the run, through Wolverine's
  outbox, when the run is saved at the end of that agent turn. If the API dies in between, the reply
  counts as sent but no other module hears of it. Closing the gap means saving the run (and the
  event) in the send itself.
- **An email can still go out twice, in one case.** An attempt claims its delivery (Queued to
  Sending, saved) before it talks to the mail server, so the same event handed over twice at the
  same moment sends one email: only one claim is saved. What remains is the process dying after the
  mail server took the email and before that is saved. Nobody can know whether the server took it,
  so after five minutes the delivery is tried again (a check every minute) and the customer may get
  it twice. Both copies carry the same `Message-ID`, which lets a mail server or a mail client drop
  the second; Mailpit keeps both. A delivery abandoned on its third attempt is left `Failed` rather
  than sent again. With SMTP the choice is between maybe twice and maybe never; this takes maybe twice.
- **Delivery status is kept on the run.** Notifications reports each email back
  (`EmailDelivered` / `EmailFailed`) and Replies records it on the run's sent reply (Queued, then
  Delivered or Failed; the first report stands). While the API drives the run, the report waits for
  the run's gate, so it and a review take turns. Chat replies have no delivery module yet: they
  stay Queued, and the inbox shows the status only for email.
- **A save over someone else's save is refused, not merged.** Runs, orders, customers and deliveries
  carry the version of the row they were read from (Postgres `xmin`); a save with an older one fails
  as a conflict (409) and nothing is written over. A report from Notifications that hits a conflict
  is retried by the event bus and reads the run again. A person who gets the conflict has to read
  and try again: nothing merges the two changes. One case is not undone: a review resumes the agent
  before the run is saved, so if that save is refused the reply may already be sent while the
  reviewer sees a conflict. The run's gate prevents it inside one API; with several it can happen.
- **A refused email is tried three times** (pauses of 0.5 s and 2 s), then left `Failed`. Wolverine
  retries any failed handler the same way and, after the last pause, moves the event to its dead
  letters (`wolverine.wolverine_dead_letters`); nothing replays them.
- **A run has a budget, a day does not.** One run may make 12 calls to the models and use 60,000
  tokens (`Llm:MaxCallsPerRun`, `Llm:MaxTokensPerRun`); past that its next call is refused. The
  check uses what earlier calls reported, so the call that crosses the token limit still runs.
  Nothing limits how many runs start, nor what a customer or a day may spend.
- **A run whose agent breaks is over.** When the agent's model fails, at the start of a run or
  after a person's verdict, the run ends as failed and what it had already sent is recorded and
  delivered. Nothing starts it again: the other reviews it had waiting are dropped with it, and a
  person answers that email by hand. The same happens to the runs open when the API restarts; a
  reply such a run had sent and not recorded is recorded at that start.
- **Inputs have a size.** The agent reads the first 20,000 characters of an email and the rest is
  dropped, with a mark saying so. A reviewer's reason takes 2,000 characters and an edited reply
  10,000; more is refused.
- **The metrics are counted on every request.** The metrics screen reads the whole audit and adds
  it up in memory. Fine for a demo; with real traffic it is a query that aggregates in the
  database or a table filled as decisions happen. The time to review is the time between the
  policy's decision and the person's verdict; in the demo that is seconds.
- **The prompt version says that a prompt changed, not what changed.** It is a hash of the
  instructions in the code. The text of an old version is in git, not in the database.
- **The reviewer is whoever the browser says.** A list of three demo reviewers; the name picked is
  recorded with the decision. No login ([ADR 0011](adr/0011-bff-ready-with-no-auth-in-this-experiment.md)).
- **Model use is counted, not priced.** A run keeps its calls to the models, the tokens the provider
  reported and the time spent waiting; a provider that reports no tokens leaves them at zero. The
  count is kept by the process that drives the run and copied onto the run when the agent stops (or
  fails to start): if the API dies in the middle, what that stretch cost is not recorded. Nothing
  turns tokens into money.
- **Inbound email is simulated.** Mailpit stands in for the mailbox and the Inbox service for the
  email provider ([ADR 0017](adr/0017-inbound-email-by-polling-the-mail-server.md)). Only a Mailpit
  source exists; IMAP or Gmail would be another `IMailboxSource`. The poller assumes one Inbox
  instance (two would read the same email; the unique `Message-ID` keeps one row, not one hand-over),
  and the count of failed attempts lives in memory, so a restart gives a failing email five more.
  Mailpit's port is fixed at 8025 and its API is open to the customer's origin with no auth.
- **The sender of an email is not authenticated.** A ticket is matched by the `From` address, and
  the reply quotes the customer's message when that address is the ticket's. `From` can be forged:
  Mailpit stamps no SPF, DKIM or DMARC result, so nothing here can tell. Someone who writes as the
  customer gets an answer sent to the real customer, with the forged text quoted under it. A real
  deployment takes the address only from an email its own mail server authenticated (`dmarc=pass`
  aligned with `From`), and quotes nothing otherwise. An email matched only by the ticket id in its
  subject is never quoted.
- **A follow-up reads the last five answered emails of its ticket.** `get_ticket` gives the agent
  each earlier email that got a reply, with that reply, oldest first: five exchanges at most, each
  message cut at 1000 characters and written on one line. An email still waiting for a person is not
  part of it, and neither is a message that did not come from the ticket's own address. The policy
  and the fact checker still read only the new draft: what was said before is context for the
  agent, never a fact about the order. The inbox does not group the emails of a ticket.
- **The webhook is signed, everything else is open.** The Inbox service signs each email it hands
  over and the API checks it; the secret is generated by the AppHost on the first run. A host
  started without `Webhook:Secret` takes unsigned calls and logs a warning. The rate limits (120
  emails a minute on the webhook, 30 on "write as a customer") count every caller together.
- **The demo reset is for development only.** `POST /api/demo/reset` and `POST /mailbox/demo/reset`
  (behind "Reset demo" in the sidebar) remove every customer, order, run, delivery and email, in the
  databases and in Mailpit, and put the samples back. They are mapped only in the Development
  environment, need the `X-Demo-Reset` header (so a page on another site cannot call them) and have
  no authentication. A run in progress when the demo is reset is forgotten; Wolverine's own tables
  are left as they are.
- **The simulator's routes change data with no authentication.** `POST /api/customers`,
  `POST /api/orders` and `PUT /api/orders/{id}/status` take any caller: whoever reaches the API can
  create a customer or move an order, and the agent then answers from that record. The experiment
  has no authentication by decision; a production system would put these behind an operator role.
- **The simulator sends as any customer.** `POST /mailbox/emails` (the Inbox service, behind "Write
  as a customer") sends an email to support from whatever address the caller gives, with no
  authentication. That is the same exposure as Mailpit's open send API, and fine for a simulator;
  a production system would not have the route. The caller chooses the sender, a one-line subject
  and the text; the recipient is always the support inbox.
- **The customer's mail shows when Mailpit received an email**, not its `Date` header, so the demo
  emails (sent with an earlier date) show the time the app started.
- **Wolverine compiles its handlers at start** (Roslyn, `WolverineFx.RuntimeCompilation`). A
  production build would pre-generate them (`codegen write`) and load them statically.

## Next step: reading the draft

**What the rules do today.** Before a draft can go out on its own, the policy extracts every
factual claim from the text and compares it with the ticket:

| Claim | English | Spanish |
|---|---|---|
| Order id | `#A-1042`, `order A-1042` | `#A-1042`, `pedido número A-1042` |
| Dates | `November 12`, `Nov 12th, 2026`, `2026-11-12` | `12 de noviembre`, `12/11`, `2026-11-12` |
| Amounts | `$129.90`, `1,500 USD` | `$1.500`, `$89,90`, `89,90 USD` |
| Status | shipped, delivered, being processed, cancelled | se despachó, fue entregado, en preparación, cancelado |
| Time promises | today, tomorrow, within…, in two days, next week | hoy, mañana, dentro de…, en dos días, la próxima semana |

Anything else that looks like a claim (a stray number, a format it does not know) is not guessed:
**the draft goes to a human.** That keeps auto-send safe, at the cost of extra reviews.

**Where rules stop.** Rules check *values*, not *meaning*. "Shipped on November 21" passes if
November 21 is any date on the order, even though it is the delivery date. Negation only works
when it sits right before the status ("has not been shipped"), not further away. Covering every
phrasing with rules is a losing game.

**Next step.** Let the LLM *read* and the code *decide*: an extractor model returns the claims it
finds as typed JSON, and the code compares each field with the ticket.

```json
{ "orderId": "A-1042",
  "dates":   [{ "field": "shippedOn", "value": "2026-11-21" }],
  "amounts": [], "status": "Shipped", "timePromises": [] }
```

`shippedOn = 2026-11-21` vs ticket `2026-11-12` → mismatch → human. The model never approves; it
only turns free text into data the code can check. Because the extractor can miss things too,
the rules stay as a second reader: if either finds an unverifiable claim, or they disagree, the
draft goes to a human.
