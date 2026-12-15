# 0017. Inbound email comes in by polling the mail server, in a service of its own

Status: Accepted

## Decision

The email a customer writes to support reaches the agent the way it would from a real mailbox:
it lands in a mail server (Mailpit), and a separate process reads it from there and hands it to the
Agent API's webhook. Three processes stand for the world outside the product and share nothing with
it but the HTTP contract:

```
Customer mail (HitlSendReply.Customer, Blazor WebAssembly, :5110)
   │  POST /api/v1/send  (Mailpit's send API: a browser has no SMTP)
   ▼
Mailpit (:8025)  keeps every email; the demo seeder writes to it by SMTP
   ▲  GET /api/v1/search?query=to:support@example.com is:unread, GET message, PUT read
   │  every 2 s
Inbox service (HitlSendReply.Inbox)  database "inbox", schema mailbox
   │  POST /api/inbound-emails  (the webhook, as before)
   ▼
Agent API
```

- **Polling Consumer.** `MailboxPoller` (a `BackgroundService` on a `PeriodicTimer`,
  `Inbox:PollInterval`, 2 s) asks the mail server for the unread email to `support@example.com`,
  oldest first. A real provider would push a webhook; a mailbox (IMAP, Gmail, Graph) is read by
  polling, and that is the pattern shown here.
- **Channel Adapter.** `IMailboxSource` (list unread, read, mark read) is the only thing that knows
  the mail server. `MailpitMailboxSource` implements it on Mailpit's REST API; an IMAP or Gmail
  source is another implementation of the same three calls, and nothing else changes.
- **Idempotent Receiver.** The email is saved with its `Message-ID`, unique per sender
  (`(from, message_id)`): an email read twice (marked unread again, a crash between saving and
  marking read) is received once. Save first, then mark read, then hand over: a failure at any step
  leaves the email to be read again, never lost. An email that keeps failing is set aside after five
  attempts (marked read, logged as an error) so it cannot stall the others.
- **What the sender says is not believed.** The `Message-ID` only dedupes within its sender (another
  sender reusing it does not drop an email); headers longer than their columns are cut and NUL
  removed; the `Date` header is believed only within the last week and never ahead of now.
- **A database of its own.** The Inbox service keeps the mailbox (`inbound_emails`,
  `email_replies`) in database `inbox` on the same Postgres, not in a schema of `hitl`: it stands for
  another company's system, and sharing the product's database would let one reach into the other.
  It migrates its own schema on start.
- **The support screens hold no data.** The Web server forwards `/api` to the Agent API and
  `/mailbox` to the Inbox service; it has no database and no mail client. It does not write email
  either: customers write from their own web, so the support inbox shows only what arrived.
- **The customer's web is WebAssembly with no server.** It sends through Mailpit's send API (Mailpit
  gives the email its `Message-ID`, as SMTP would) and lists its own email with the search, which
  does not mark anything read. It opens only replies to the customer: opening an email to support
  would mark it read before the poller sees it. Mailpit's HTTP port is fixed (8025) and its API
  answers only the customer's origin (`MP_API_CORS=http://localhost:5110`), because a static app
  reads its settings from `wwwroot/appsettings.json` and cannot be told a port chosen at run time.

## Alternatives discarded and why

- **Mailpit's webhook** (`--webhook-url`). Push is simpler, but it is Mailpit's own feature: a real
  mailbox read over IMAP has none, and the experiment wants the pattern that carries over.
- **The Web server saves the email directly** (as it did). The support screens then owned a
  database and the "provider" lived inside the product; the boundary was invisible.
- **A schema `mailbox` in `hitl`.** Cheaper, but the product's migrations and the provider's would
  share a database that, in real life, belongs to two companies.
- **The customer writes from the support inbox** ("send as a customer"). It mixed two roles on one
  screen; a separate web makes the two sides of the email visible.
- **SMTP from a small server for the customer.** A browser cannot speak SMTP; the send API reaches
  the same mailbox without another process.

## Evidence

`InboxIngestionTests` (Testcontainers Postgres, a fake `IMailboxSource`): a new message is saved,
marked read and handed over; a message read again is received once; one that keeps failing is set
aside after its last attempt and the others go on; headers are cut; mail not to support is skipped;
another sender reusing a `Message-ID` does not drop the email; the `Date` is clamped; with the agent
down the email is kept as `NotifyFailed`; a sender with no ticket is `Unmatched`.
`MailpitMailboxSourceTests` (a Mailpit container): listed oldest first, read whole, gone once
marked. `SolutionTests`: `The_inbox_service_shares_only_the_http_contract_with_the_product`,
`The_web_holds_no_database`, `The_customer_mail_knows_only_the_mail_server`. The browser smoke writes
from the customer's web and reads the approved reply there and in Mailpit.
