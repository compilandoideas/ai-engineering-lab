using HitlSendReply.Common.Application.Messaging;
using HitlSendReply.Contracts.Orders;
using HitlSendReply.Contracts.Replies.InboundEmails;
using HitlSendReply.Modules.Orders.Application.Customers.CreateCustomer;
using HitlSendReply.Modules.Orders.Application.Orders.CreateOrder;
using HitlSendReply.Modules.Orders.Domain.Customers;
using HitlSendReply.Modules.Replies.Domain.Publishing;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Approval;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using HitlSendReply.Modules.Replies.Infrastructure.Audit;
using HitlSendReply.Modules.Replies.Infrastructure.Gateway;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Runs;
using HitlSendReply.Modules.Replies.Infrastructure;
using HitlSendReply.Modules.Replies.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HitlSendReply.Modules.Replies.IntegrationTests.Database;

/// <summary>
/// The Postgres stores behave as the in-memory ones the other tests use: per run, idempotent where
/// it matters, and the run reads back as it was saved.
/// </summary>
public sealed class PostgresStoreTests(RepliesDatabase database) : IClassFixture<RepliesDatabase>
{
    private static string NewRunId() => Guid.NewGuid().ToString("n");

    // A rejection must be found however the model typed the id when it was recorded: missing it
    // would let the next draft on that ticket be sent without a person.
    [DockerFact]
    public async Task A_rejection_is_found_however_the_ticket_id_was_typed()
    {
        (string Recorded, string Asked)[] cases = [("T-1002 ", "T-1002"), (" t-1002", "T-1002"), ("T-1002", " t-1002 ")];

        foreach (var (recorded, asked) in cases)
        {
            var history = new ReviewHistory(database.Contexts, NewRunId());

            await history.RecordRejectionAsync(ReplyKey.For(new TicketId(recorded), "Draft."), "Wrong tone.");

            Assert.True(await history.HasRejectionAsync(new TicketId(asked)), $"recorded '{recorded}', asked '{asked}'");
        }
    }

    // The typed ids changed no column: the tables are the ones the last migration left.
    [DockerFact]
    public async Task The_model_matches_the_last_migration()
    {
        await using var db = await database.Contexts.CreateDbContextAsync();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [DockerFact]
    public async Task The_migration_seeds_the_tickets_of_both_languages()
    {
        var directory = new TicketDirectory(database.Contexts, database.Catalog);

        var english = await directory.ForAsync(Language.En);
        var spanish = await directory.ForAsync(Language.Es);

        Assert.Equal(SampleTickets.For(Language.En).Select(t => t.Id.Value).Order(), english.Select(t => t.Id.Value));
        Assert.Equal("mateo.rojas@example.com", spanish.Single(t => t.Id.Value == "T-1002").CustomerAddress);
    }

    [DockerFact]
    public async Task Every_sample_ticket_carries_the_orders_the_Orders_module_has_for_its_customer()
    {
        var directory = new TicketDirectory(database.Contexts, database.Catalog);

        foreach (var language in new[] { Language.En, Language.Es })
        {
            var fromCatalog = (await directory.ForAsync(language)).ToDictionary(t => t.Id);

            // The samples the tests and evals use without an Orders module say the same as its seed.
            Assert.All(SampleTickets.For(language), sample =>
            {
                var order = Assert.Single(fromCatalog[sample.Id].Orders);
                var expected = Assert.Single(sample.Orders);
                Assert.Equal(
                    (expected.Id, expected.Status, expected.ShippedOn, expected.EstimatedDelivery, expected.Total, expected.Currency),
                    (order.Id, order.Status, order.ShippedOn, order.EstimatedDelivery, order.Total, order.Currency));
                Assert.Equal(expected.Lines, order.Lines);
            });
        }
    }

    [DockerFact]
    public async Task A_run_finds_tickets_of_its_language_whatever_the_case()
    {
        var spanish = new TicketRepository(database.Contexts, database.Catalog, Language.Es);

        var ticket = await spanish.FindAsync(new TicketId("t-1002"));

        Assert.Equal(("T-1002", Language.Es, "mateo.rojas@example.com"), (ticket!.Id.Value, ticket.Language, ticket.CustomerAddress));
        Assert.Equal(("A-1077", OrderStatus.Delivered), (Assert.Single(ticket.Orders).Id, ticket.Orders[0].Status));
        Assert.Equal("Juego de café de cerámica", Assert.Single(ticket.Orders[0].Lines).Name);
        Assert.Null(await spanish.FindAsync(new TicketId("T-9999")));
    }

    [DockerFact]
    public async Task A_customer_created_in_Orders_gets_a_ticket_that_reads_their_orders()
    {
        var address = $"{Guid.NewGuid():n}@example.com";
        await using var scope = database.Services.CreateAsyncScope();
        var createCustomer = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateCustomerCommand, CustomerDto>>();
        var createOrder = scope.ServiceProvider.GetRequiredService<ICommandHandler<CreateOrderCommand, OrderDto>>();
        var directory = new TicketDirectory(database.Contexts, database.Catalog);

        // The customer is saved with the event in the outbox; the Replies module hears it and opens the ticket.
        var customer = (await createCustomer.Handle(new CreateCustomerCommand("Camila Reyes", address, "es"), default)).Value;
        Ticket? opened = null;

        for (var i = 0; i < 200 && opened is null; i++)
        {
            await Task.Delay(50);
            opened = (await directory.ForAsync(Language.Es)).SingleOrDefault(t => t.CustomerAddress == address);
        }

        Assert.NotNull(opened);
        Assert.Equal((Channel.Email, false), (opened.Channel, opened.IsClosed));
        Assert.Empty(opened.Orders);
        Assert.DoesNotContain(await directory.ForAsync(Language.En), t => t.Id == opened.Id);

        var order = await createOrder.Handle(
            new CreateOrderCommand(new CustomerId(customer.Id), null, "Processing", null, new DateOnly(2027, 1, 8), [new CreateOrderLine("Silla", 2, 75.00m)]), default);
        Assert.True(order.IsSuccess);

        var ticket = await new TicketRepository(database.Contexts, database.Catalog, Language.Es).FindAsync(opened.Id);
        var read = Assert.Single(ticket!.Orders);
        Assert.Equal((order.Value.Number, OrderStatus.Processing, 150.00m), (read.Id, read.Status, read.Total));
        Assert.Equal(("Silla", 2), (read.Lines[0].Name, read.Lines[0].Quantity));
    }

    [DockerFact]
    public async Task A_run_reads_back_as_it_was_saved()
    {
        var runs = new RunRepository(database.Contexts, database.Services.GetRequiredService<IServiceScopeFactory>());
        var run = Run.Start(new RunId(NewRunId()), new TicketId("T-1002"), "El paquete llegó dañado.", RunMode.Scenario, 2, language: Language.Es);
        await runs.AddAsync(run);
        var prompt = ApprovalPrompt.Create("call-1", new TicketId("T-1002"), "li.wang@example.com", Channel.Email, "Draft.",
            PolicyDecision.Human(PolicyStage.Judge, "Promises a refund."));
        var sent = SentReply.Create(ReplyKey.For(new TicketId("T-1002"), "Sent."), "li.wang@example.com", Channel.Email, "Sent.", DateTimeOffset.UtcNow);
        run.Advance(awaitingReview: true, [prompt], "Waiting for a person.", [sent]);
        await runs.UpdateAsync(run);

        var saved = await runs.FindAsync(run.Id);

        Assert.Equal((RunMode.Scenario, 2, RunStatus.AwaitingReview, "Waiting for a person.", Language.Es), (saved!.Mode, saved.Scenario, saved.Status, saved.FinalText, saved.Language));
        Assert.Equal(prompt, Assert.Single(saved.PendingReviews));
        Assert.Equal(sent.Key, Assert.Single(saved.Sent).Key);
        Assert.Null(await runs.FindAsync(new RunId("no-such-run")));
    }

    [DockerFact]
    public async Task The_gateway_sends_a_text_once_per_run_and_runs_do_not_see_each_other()
    {
        var runId = NewRunId();
        var gateway = new ReplyGateway(database.Contexts, runId, TimeProvider.System);
        var key = ReplyKey.For(new TicketId("T-1001"), "Your order ships today.");

        var first = await gateway.TrySendAsync(key, "ana.perez@example.com", Channel.Email, "Your order ships today.");
        var second = await gateway.TrySendAsync(key, "ana.perez@example.com", Channel.Email, "Your order ships today.");

        Assert.Equal((true, false), (first, second));
        Assert.True(await gateway.HasSentAsync(key));
        Assert.Equal("Your order ships today.", Assert.Single(await gateway.SentAsync()).Text);
        Assert.False(await new ReplyGateway(database.Contexts, NewRunId(), TimeProvider.System).HasSentAsync(key));
    }

    [DockerFact]
    public async Task The_ledger_keeps_the_last_authorizer_and_the_history_its_rejections()
    {
        var runId = NewRunId();
        var ledger = new ApprovalLedger(database.Contexts, runId);
        var history = new ReviewHistory(database.Contexts, runId);
        var key = ReplyKey.For(new TicketId("T-1002"), "Draft.");

        await ledger.AuthorizeAsync(key, "policy");
        await ledger.AuthorizeAsync(key, "luis");
        await history.RecordRejectionAsync(ReplyKey.For(new TicketId("T-1002"), "Other."), "Wrong tone.");

        Assert.Equal("luis", await ledger.FindAuthorizerAsync(key));
        Assert.Null(await ledger.FindAuthorizerAsync(ReplyKey.For(new TicketId("T-1002"), "Never authorized.")));
        Assert.True(await history.WasRejectedAsync(ReplyKey.For(new TicketId("T-1002"), "Other.")));
        Assert.True(await history.HasRejectionAsync(new TicketId("t-1002")));
        Assert.False(await new ReviewHistory(database.Contexts, NewRunId()).HasRejectionAsync(new TicketId("T-1002")));
    }

    [DockerFact]
    public async Task The_audit_reads_back_in_order_from_the_run_and_from_the_trail()
    {
        var runId = NewRunId();
        var audit = new AuditLog(database.Contexts, runId, TimeProvider.System);

        await audit.RecordAsync("policy-decision", "call-1", new TicketId("T-1002"), "hash", outcome: "NeedsHuman", actor: "policy");
        await audit.RecordAsync("human-approved", "call-1", new TicketId("T-1002"), "hash", actor: "luis");

        Assert.Equal(["policy-decision", "human-approved"], (await audit.EntriesAsync()).Select(e => e.Event));
        Assert.Equal(["policy-decision", "human-approved"], (await new AuditTrail(database.Contexts).ForRunAsync(new RunId(runId))).Select(e => e.Event));
    }

    [DockerFact]
    public async Task The_first_delivery_of_an_email_registers_the_run_and_a_repeat_gets_its_result()
    {
        var log = new InboundEmailLog(database.Contexts);
        var emailId = Guid.NewGuid().ToString("n");
        var registered = 0;
        Task<InboundEmailResult> Register()
        {
            registered++;
            return Task.FromResult(new InboundEmailResult(InboundEmailStatus.Started, "run-7", "T-1002", null));
        }

        var first = await log.GetOrRegisterAsync(emailId, Register);
        var second = await log.GetOrRegisterAsync(emailId, Register);

        Assert.Equal(1, registered);
        Assert.Equal((false, true), (first.Duplicate, second.Duplicate));
        Assert.Equal(("run-7", InboundEmailStatus.Started), (second.Result.RunId, second.Result.Status));
    }

    [DockerFact]
    public async Task On_start_the_runs_an_earlier_process_left_open_are_failed_with_the_reason()
    {
        var runs = new RunRepository(database.Contexts, database.Services.GetRequiredService<IServiceScopeFactory>());
        var open = Run.Start(new RunId(NewRunId()), new TicketId("T-1002"), "hi", RunMode.Scenario);
        var done = Run.Start(new RunId(NewRunId()), new TicketId("T-1001"), "hi", RunMode.Scenario);
        done.Advance(awaitingReview: false, [], "Done.", []);
        await runs.AddAsync(open);
        await runs.AddAsync(done);

        await database.Services.CloseInterruptedRunsAsync();

        var interrupted = await runs.FindAsync(open.Id);
        Assert.Equal((RunStatus.Failed, DependencyInjection.InterruptedReason), (interrupted!.Status, interrupted.Error));
        Assert.Equal(RunStatus.Completed, (await runs.FindAsync(done.Id))!.Status);
    }

    [DockerFact]
    public async Task On_start_a_reply_the_earlier_process_sent_and_never_recorded_is_recorded_and_announced()
    {
        // The process died between the reply gateway taking the reply and the run being saved.
        var runs = database.Services.GetRequiredService<IRunRepository>();
        var open = Run.Start(new RunId(NewRunId()), new TicketId("T-1002"), "The package arrived damaged.", RunMode.Scenario);
        await runs.AddAsync(open);
        var text = "Our records show that order #A-1077 was delivered on November 7.";
        await new ReplyGateway(database.Contexts, open.Id.Value, TimeProvider.System)
            .TrySendAsync(ReplyKey.For(new TicketId("T-1002"), text), "li.wang@example.com", Channel.Email, text);

        await database.Services.CloseInterruptedRunsAsync();

        var closed = await runs.FindAsync(open.Id);
        Assert.Equal(RunStatus.Failed, closed!.Status);
        Assert.Equal(text, Assert.Single(closed.Sent).Text);
        Assert.Equal(text, (await database.Received.WaitForAsync(open.Id.Value))?.Text);
    }

    [DockerFact]
    public async Task On_start_an_email_claimed_and_never_registered_is_freed()
    {
        // The process died between claiming the email id and registering its run.
        var emailId = Guid.NewGuid().ToString("n");

        await using (var db = await database.Contexts.CreateDbContextAsync())
        {
            db.InboundEmails.Add(new InboundEmailRow { EmailId = emailId });
            await db.SaveChangesAsync();
        }

        await database.Services.PrepareRepliesDatabaseAsync();
        var log = new InboundEmailLog(database.Contexts);
        var (result, duplicate) = await log.GetOrRegisterAsync(
            emailId, () => Task.FromResult(new InboundEmailResult(InboundEmailStatus.Unmatched, null, null, "No ticket.")));

        Assert.False(duplicate);
        Assert.Equal(InboundEmailStatus.Unmatched, result.Status);
    }
}
