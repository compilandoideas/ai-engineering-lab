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
| The agent's model fails after a person's verdict was taken | The run ends as failed with the reason and waits for nobody; a reply the person approved that had already left is recorded and handed to delivery. The reviewer gets a conflict (409) that says why. | `An_agent_that_breaks_after_an_approval_fails_the_run_and_the_approved_reply_still_leaves`, `An_agent_that_breaks_after_a_rejection_fails_the_run_and_sends_nothing`, `A_run_that_failed_while_it_continued_takes_no_second_review` |
| The agent keeps writing drafts the policy blocks | After four rounds nothing more is asked: the run ends with nothing sent and says it stopped. | `A_run_out_of_rounds_says_so_and_sends_nothing` |
| The model writes the ticket id its own way ("t-1001 ") | Once it names the run's ticket, the run's own id is used to evaluate, approve and send. | `A_ticket_id_the_model_typed_its_own_way_is_the_runs_ticket` |
| The agent breaks with an error that names a host, a key or what the provider answered | The run keeps one fixed sentence per kind of failure; the exception goes to the server log only. | `What_the_provider_or_the_database_said_never_reaches_the_run`, `A_run_that_cannot_start_is_failed_with_the_reason_and_sends_nothing` |
| A run asks the models more than it may | The next call is refused before the provider is reached. A judge out of budget fails closed; an agent out of budget ends the run as failed. | `A_judge_out_of_budget_cannot_be_asked_so_the_policy_sends_the_draft_to_a_person`, `An_agent_out_of_budget_ends_the_run_as_failed_and_sends_nothing` |
| The model writes something false | Not a failure of the system, the case it is built for: the fact check or the judge sends it to a person. | `Escalates_claims_it_cannot_verify`, `A_clear_judge_cannot_override_unverified_facts` |

## People

| What happens | What the system does | Backed by |
|---|---|---|
| Two reviewers answer the same review | The first one counts, the second gets a conflict (409), and one email is sent. | `A_review_answered_twice_is_a_conflict_and_sends_once` |
| A review arrives before the run has started | Conflict (409): there is nothing to review yet. | `A_review_before_the_run_has_started_is_a_conflict` |
| The reviewer's edit states a wrong fact | Refused (422); the review stays open. | `An_edit_that_breaks_the_order_facts_is_refused_and_the_review_stays_pending` |
| The reviewer closes the page while the agent continues | The verdict is applied whole: the agent finishes and the run is saved. | `A_reviewer_who_leaves_while_the_agent_continues_does_not_stop_it` |
| A reviewer's name, reason or edit is larger than what is stored | Refused (400); the review stays open. | `A_review_longer_than_what_is_stored_is_refused_and_stays_pending` |
| Two saves on the same run, order, customer or delivery | The one that read an older version is refused; nothing is written over. | `A_save_that_read_the_run_before_another_save_is_refused` |

## Messages and email

| What breaks | What the system does | Backed by |
|---|---|---|
| The same inbound email is delivered twice | One run: the first delivery of an email id wins and the repeat gets its result. | `The_same_email_delivered_twice_starts_one_run`, `The_first_delivery_of_an_email_registers_the_run_and_a_repeat_gets_its_result` |
| An email is larger than the agent reads | The agent reads, and the run keeps, its first 20,000 characters; the rest is dropped and marked as dropped. | `An_email_longer_than_the_agent_reads_is_cut_and_marked`, `A_cut_never_splits_a_character_in_two` |
| An email id or a sender is longer than what is stored | Refused (400) before anything is claimed. | `The_webhook_rejects_an_id_or_a_sender_longer_than_it_stores` |
| More emails arrive in a minute than the webhook takes, or one is larger than it reads | 429 or 413. The Inbox service keeps the email as not handed over, and a retry hands it over. | `Past_the_limit_of_emails_a_minute_the_webhook_answers_429`, `An_email_larger_than_the_webhook_reads_is_refused`, `When_the_agent_is_down_the_email_is_kept_and_a_retry_hands_it_over` |
| A call to the webhook is not signed by the Inbox service | Refused (401) before it is read as an email. | `An_email_with_no_signature_or_another_secret_or_a_changed_body_is_refused` |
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
| The API died between recording a reply and saving its run | On the next start the run is closed as failed and the reply it had sent is recorded on it, so its email leaves. | `On_start_a_reply_the_earlier_process_sent_and_never_recorded_is_recorded_and_announced` |
| The API died between claiming an email id and registering its run | On the next start the claim is freed: the next delivery of that email registers its run. | `On_start_an_email_claimed_and_never_registered_is_freed` |
| The run cannot be saved when it starts | Saved again, three times in all, before the failure is logged. | `A_run_that_cannot_be_saved_when_it_starts_is_saved_again` |
| A database is down | `/health` answers 503 and names it; `/alive` still answers. Aspire waits on `/health` before starting what depends on the service. | `Health_names_each_database_and_fails_when_the_database_is_gone_while_alive_still_answers` |
| The mail server is down | `/health` answers degraded and names it. An email is tried three times and then left failed, which the inbox shows on the reply; nothing sends it again later. | `A_refused_email_is_tried_three_times_then_failed` |

## Not handled

These are known and left as they are. Each is explained in [limits.md](limits.md).

- **The process dies after the mail server took an email and before that is saved.** The email is
  sent again five minutes later, with the same `Message-ID`. With SMTP the choice is between maybe
  twice and maybe never.
- **A failed run is not started again.** When the agent breaks, at the start or after a review, the
  run ends as failed and the email stays answered or not as it was. Nobody retries it: a person
  reads the reason in the inbox and answers by hand.
- **The run cannot be saved after a review, even on the retries of its start.** The reply is in the
  reply gateway and the run does not record it until the API starts again.
- **Several API instances.** The run's gate is in memory: with two instances a review could resume
  the agent twice. One instance is assumed.
- **An event that fails every retry.** It goes to Wolverine's dead letters and nothing replays it.
- **A fallback model.** When the provider is down for longer than the retries, live runs fail until
  it is back. No second provider is tried.
