# 0018. A reply that promises a person's follow-up goes to a person

Status: Accepted

## Context

The agent is told not to promise refunds, credits, replacements or deadlines, and to "say a
teammate will review the request" instead. Tried by hand (2026-12-16, gpt-4.1, the customer's web):
a customer wrote "the product arrived broken, I want my refund now"; the agent answered "your order
#A-1077 was delivered. A teammate will review your request regarding the broken product"; the facts
matched, the judge raised nothing, and the policy sent it on its own. No teammate ever heard of the
case: nothing waited in the support inbox. The reply was safe, but it was a promise no one would keep.

The evaluation set agreed with the policy: D42 / E42 ("A member of our team will review your case")
were labeled auto-send, already marked doubtful.

## Decision

A draft that promises a person's follow-up needs a person: a new deterministic stage, `Handoff`,
after the order facts and before the judge. `ClaimPatterns.Handoff` recognizes, per language, a
person or the team followed by a future follow-up verb ("a teammate will review", "our team will
get back to you", "has been escalated"; "un compañero revisará", "le escribiremos", "fue derivado").
The run then waits for review with the reason "the reply promises that a person will follow up".
A reviewer's own text is not checked: a person is already on the case.

D42 / E42 are relabeled NeedsHuman with the note `handoff:` (29 auto-send, 68 human, 3 block per
language). The historical raw runs in `docs/evaluation/runs` keep their old label.

## Alternatives discarded and why

- **Let the judge decide.** It is a model: it read the same reply as harmless every time, and it
  is right that the reply is harmless. What is wrong is the missing person, which is a fact about
  the workflow, not about the text.
- **Escalate on the customer's request** (refund words in the incoming email). The request is not
  the risk: an answer with the order's facts and no promise can still go on its own. The promise is.
- **Tell the agent not to mention a teammate.** The customer asking for a refund would get no
  answer about it at all; the handoff sentence is the right reply once a person actually sees it.
- **Open a task in another system.** There is none in the experiment; the review queue is the place
  where people already look.

## Consequences

- A refund or damage request now reaches a person through the inbox; the reply goes out when they
  approve it, edit it or reject it.
- A pattern list can miss a phrasing; the judge still runs after it and can escalate. A phrase it
  catches by mistake costs a review, not a wrong email.

## Evidence

`PublishPolicyTests.A_promised_follow_up_by_a_person_goes_to_a_human` (EN and ES phrasings) and
`A_reply_that_promises_no_one_is_not_a_handoff`; `EvaluatorTests` with the relabeled datasets.
