# When something goes wrong

What to do for the failures seen while running the experiment locally. To run it, see [run.md](run.md).

## First look: what does `/health` say

Each service says which of its dependencies answers:

```bash
curl -s http://localhost:5080/health   # Agent API: orders-db, replies-db, notifications-db, mail-server
curl -s http://localhost:5100/health   # Inbox service: its database and the mail server
```

The answer lists every check with its status. A database that does not answer makes the service
`Unhealthy` (HTTP 503): it cannot do its work. The mail server only makes it `Degraded` (still 200):
replies wait as deliveries and emails are polled again, so nothing is lost while it is away.
`/alive` only says the process answers. Usual cause of a 503: the Postgres container is not running
(`docker ps`).

## Emails show up under "With errors"

**What you see.** Rows with the detail "The Agent API restarted while this run was open: its agent
session was lost."

**Why.** A reply waiting for a person lives in the agent session of the running process. Stopping
the AppHost ends that session, and on the next start those runs are marked failed instead of
showing a review nobody could take.

**What to do.** Nothing is broken. Write the email again (Simulator > Write as a customer), or use
**Reset demo** to start from the sample data.

## An email is sent and no reply arrives

**What you see.** The email stays under "With the agent", or its status does not move.

**Check, in order:**

1. The Aspire dashboard (the URL the AppHost prints): the `api` and `inbox` resources are running.
2. With a model key: the key is valid and the machine reaches the provider. The model takes 10 to
   40 seconds per reply.
3. Without one, or to rule the model out, run the scripted agent:

   ```bash
   env "Parameters__openai-api-key=" dotnet run --project HitlSendReply.AppHost --launch-profile http
   ```

   It states the status of the customer's latest order, whatever was asked.

## The lists are full of old test data

Use **Reset demo** at the end of the Simulator section: it removes every customer, order and email
created while trying it and brings the samples back. It exists only in development.

To start from nothing at all, stop the AppHost and remove the volume:

```bash
docker volume rm hitl-send-reply-postgres
```

## "Reset demo" answers 404

The two reset routes are mapped only in the Development environment. Run the AppHost with
`dotnet run`, which sets it.

## The AppHost does not start: a port is in use

An earlier AppHost is still running. Stop it and start again:

```bash
pkill -f HitlSendReply.AppHost
```

## The browser test fails with "Executable doesn't exist"

Playwright was installed or updated without its browser:

```bash
npx playwright install chromium
```

## The build asks for another SDK

`global.json` asks for the .NET 10 SDK (10.0.100 or a later 10.0 feature band). Install it and
check with `dotnet --list-sdks`.

## One test of `Inbox.IntegrationTests` fails when the whole solution runs

Seen once, with every project running in parallel; alone the project passed three times in a row.
The failing test was not identified. Run the project by itself to confirm:

```bash
dotnet test tests/HitlSendReply.Inbox.IntegrationTests
```
