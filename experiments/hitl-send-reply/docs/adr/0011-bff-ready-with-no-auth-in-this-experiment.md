# 0011. BFF-ready, with no auth in this experiment

Status: Accepted

## Decision

BFF-ready, with no auth in this experiment.

## Alternatives discarded and why

Adding a login now. It would add a provider and setup to an experiment about
approvals. The shape is ready: the browser only calls its own server, and the server forwards
`/api`. Adding auth changes three things: cookie login on the Web server, a request transform on
the `MapForwarder` in `src/frontend/web/HitlSendReply.Web/Program.cs` that attaches the access token,
and JWT validation plus the reviewer taken from the token (not from the request body) on the API.
The client and the contract do not change.

## What stands in for it

The reviewer is declared, not proven. The review composer has a "Reviewing as" list with three demo
reviewers (`ReviewerSession`); the one picked is sent with each decision and recorded as the actor
of the audit entry and as the authorizer of the approval. It shows where the reviewer's identity
goes and lets a demo tell two reviewers apart. It proves nothing: whoever reaches the API can send
any name. With a login the name comes from the token and the list goes away.
