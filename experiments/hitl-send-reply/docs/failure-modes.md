# Failure modes

What happens when something breaks, and the test that shows it. "Fail closed" means the draft goes
to a person instead of to the customer. What is not handled is listed too, at the end.

## The models

| What breaks | What the system does | Backed by |
|---|---|---|
| The judge's model is down or answers an error | Fail closed: the draft waits for a person, with the error as the reason. | `Judge_error_goes_to_a_human`, `S7_judge_down_goes_to_a_human` |
| The judge is slow | Fail closed after the judge's time limit. | `Judge_timeout_goes_to_a_human` |
| The judge answers something that is not a verdict | Fail closed: no verdict is read as "escalate". | `No_judge_output_produces_auto_send_when_a_verifiable_check_fails` |
| The provider is slow or answers 429 or 5xx | The call has a time limit and is tried again a set number of times, waiting longer each time. Then the judge fails closed, or the agent's run ends as failed. | `The_provider_is_called_with_the_time_limit_and_the_tries_of_the_configuration` |
| The agent's model fails before it drafts | The run ends as failed with the reason, and nothing is sent. The inbox shows why. | `A_run_that_cannot_start_is_failed_with_the_reason_and_sends_nothing`, `A_run_that_failed_to_start_shows_why` |
| The agent's model fails right after a reply went out | The run ends as failed, and the reply that was already let out is still recorded and handed to delivery. | `A_reply_sent_before_the_agent_broke_is_still_recorded_and_announced` |
| A run asks the models more than it may | The next call is refused before the provider is reached. A judge out of budget fails closed; an agent out of budget ends the run as failed. | `A_judge_out_of_budget_cannot_be_asked_so_the_policy_sends_the_draft_to_a_person`, `An_agent_out_of_budget_ends_the_run_as_failed_and_sends_nothing` |
| The model writes something false | Not a failure of the system, the case it is built for: the fact check or the judge sends it to a person. | `Escalates_claims_it_cannot_verify`, `A_clear_judge_cannot_override_unverified_facts` |

## People

| What happens | What the system does | Backed by |
|---|---|---|
| Two reviewers answer the same review | The first one counts, the second gets a conflict (409), and one email is sent. | `A_review_answered_twice_is_a_conflict_and_sends_once` |
| A review arrives before the run has started | Conflict (409): there is nothing to review yet. | `A_review_before_the_run_has_started_is_a_conflict` |
| The reviewer's edit states a wrong fact | Refused (422); the review stays open. | `An_edit_that_breaks_the_order_facts_is_refused_and_the_review_stays_pending` |
| Two saves on the same run, order, customer or delivery | The one that read an older version is refused; nothing is written over. | `A_save_that_read_the_run_before_another_save_is_refused` |

## Messages and email

| What breaks | What the system does | Backed by |
|---|---|---|
| The same inbound email is delivered twice | One run: the first delivery of an email id wins and the repeat gets its result. | `The_same_email_delivered_twice_starts_one_run`, `The_first_delivery_of_an_email_registers_the_run_and_a_repeat_gets_its_result` |
| The Agent API is down when an email arrives | The Inbox service keeps the email and hands it over on a retry, once. | `When_the_agent_is_down_the_email_is_kept_and_a_retry_hands_it_over`, `A_retry_does_not_hand_over_an_email_twice` |
| An email keeps failing to be received | Set aside after its last attempt; the others go on. | `A_message_that_keeps_failing_is_set_aside_after_its_last_attempt_and_the_others_go_on` |
| The run cannot be saved | Its event is not published either: both are in one transaction. | `A_run_that_cannot_be_saved_publishes_nothing` |
| The "reply sent" event is handed over twice | One email: the same reply is queued once, and an attempt claims the delivery before it talks to the mail server. | `The_same_reply_delivered_twice_sends_one_email`, `Two_attempts_at_the_same_moment_send_one_email` |
| The mail server refuses the email | Tried three times, then left failed; the inbox shows it on the reply. | `A_refused_email_is_tried_three_times_then_failed`, `A_failed_email_marks_the_reply_as_failed_with_the_reason` |
| The process dies while sending an email | The claim gets old and another attempt takes the delivery over, with the same `Message-ID`. On its last attempt it is given up instead of sent again. | `A_delivery_left_while_sending_is_tried_again_once_its_claim_is_old`, `An_abandoned_last_attempt_is_given_up_instead_of_sent_again`, `Every_attempt_of_one_delivery_carries_the_same_message_id_and_another_delivery_another` |
| A delivery report arrives twice or late | The first outcome stands. | `A_report_that_arrives_again_changes_nothing_and_does_not_fail` |

## The process and what it depends on

| What breaks | What the system does | Backed by |
|---|---|---|
| The API restarts with runs in progress | Replies waiting for a person, approvals and deliveries are in Postgres. A run that was open is closed as failed with the reason: the agent's session lived in memory. | `On_start_the_runs_an_earlier_process_left_open_are_failed_with_the_reason`, `A_run_without_its_agent_session_can_be_read_but_not_reviewed` |
| A database is down | `/health` answers 503 and names it; `/alive` still answers. Aspire waits on `/health` before starting what depends on the service. | `Health_names_each_database_and_fails_when_the_database_is_gone_while_alive_still_answers` |
| The mail server is down | `/health` answers degraded and names it. An email is tried three times and then left failed, which the inbox shows on the reply; nothing sends it again later. | `A_refused_email_is_tried_three_times_then_failed` |

## Not handled

These are known and left as they are. Each is explained in [limits.md](limits.md).

- **The process dies after the mail server took an email and before that is saved.** The email is
  sent again five minutes later, with the same `Message-ID`. With SMTP the choice is between maybe
  twice and maybe never.
- **The API dies between recording a reply and saving its run.** The reply counts as sent and no
  other module hears of it.
- **The agent's model fails while a review is being resumed.** The reviewer gets an error; if the
  approved reply had already gone through the send tool, it is recorded as sent but the run does not
  record it, so no email leaves unless a later review on that run goes through. The start of a run
  handles this case; a resume does not.
- **Several API instances.** The run's gate is in memory: with two instances a review could resume
  the agent twice. One instance is assumed.
- **An event that fails every retry.** It goes to Wolverine's dead letters and nothing replays it.
- **A fallback model.** When the provider is down for longer than the retries, live runs fail until
  it is back. No second provider is tried.
