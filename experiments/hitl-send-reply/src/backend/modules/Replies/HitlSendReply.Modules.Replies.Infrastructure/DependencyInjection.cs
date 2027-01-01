using HitlSendReply.Modules.Replies.Application.Abstractions.Metrics;
using HitlSendReply.Modules.Replies.Infrastructure.Metrics;
using HitlSendReply.Common.Infrastructure.Health;
using HitlSendReply.Modules.Orders.PublicApi;
using HitlSendReply.Modules.Replies.Application.Abstractions.Approval;
using HitlSendReply.Modules.Replies.Application.Abstractions.Audit;
using HitlSendReply.Modules.Replies.Application.Abstractions.Runs;
using HitlSendReply.Modules.Replies.Application.Abstractions.Sessions;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Repositories;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Services;
using HitlSendReply.Modules.Replies.Domain.Services;
using HitlSendReply.Modules.Replies.Domain.Runs;
using HitlSendReply.Modules.Replies.Domain.Tickets;
using HitlSendReply.Modules.Replies.Infrastructure.Agent;
using HitlSendReply.Modules.Replies.Infrastructure.Approval;
using HitlSendReply.Modules.Replies.Infrastructure.Audit;
using HitlSendReply.Modules.Replies.Infrastructure.Llm;
using HitlSendReply.Modules.Replies.Infrastructure.Gateway;
using HitlSendReply.Modules.Replies.Infrastructure.Repositories;
using HitlSendReply.Modules.Replies.Infrastructure.Runs;
using HitlSendReply.Modules.Replies.Infrastructure.Sessions;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Gateway;
using HitlSendReply.Modules.Replies.Domain.Abstractions.Judge;
using HitlSendReply.Modules.Replies.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace HitlSendReply.Modules.Replies.Infrastructure;

/// <summary>The Replies module's registration: what lives for the process and what lives for one run.</summary>
public static class DependencyInjection
{
    /// <summary>The connection string the AppHost gives the API: the shared database, this module's schema.</summary>
    public const string DatabaseName = "hitl";

    /// <summary>
    /// Everything the Replies module needs besides its handlers (AddApplication scans those). With the
    /// "hitl" connection string the stores are Postgres; without it (tests, evals) they are in memory.
    /// </summary>
    public static IServiceCollection AddRepliesModule(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetConnectionString(DatabaseName) is { Length: > 0 } connectionString)
            services.AddRepliesDatabase(connectionString);

        // The runs this process drives stay in memory: an agent session cannot be saved.
        services.AddSingleton<IActiveRuns, InMemoryActiveRuns>();
        services.TryAddSingleton<IRunRepository, InMemoryRunRepository>();
        services.TryAddSingleton<IInboundEmailLog, InMemoryInboundEmailLog>();
        // With the Orders module in the container the tickets carry its orders; alone, the sample ones.
        services.TryAddSingleton<ITicketDirectory>(sp => new InMemoryTicketDirectory(sp.GetService<IOrderCatalog>()));
        services.TryAddSingleton<IAuditTrail, InMemoryAuditTrail>();
        services.TryAddSingleton<IReviewRecords, InMemoryReviewRecords>();
        services.AddSingleton<ITicketMatcher, TicketMatcher>();

        // Models from the "Llm" configuration section (OPENAI_API_KEY as fallback), MAF runs.
        services.AddOptions<LlmOptions>()
            .BindConfiguration(LlmOptions.SectionName)
            .Validate(
                options => options.Judge.ToLowerInvariant() is "simple" or "rubric",
                "Llm:Judge must be simple or rubric.")
            .ValidateOnStart();
        services.AddSingleton(sp => new LiveModels(LlmSettings.From(
            sp.GetRequiredService<IOptions<LlmOptions>>().Value,
            sp.GetRequiredService<IConfiguration>()["OPENAI_API_KEY"])));
        services.AddSingleton<IRunSessionFactory, RunSessionFactory>();

        // Each run gets its own scope: tickets, reply gateway, ledger, audit, review history and policy.
        services.AddRunScope();

        return services;
    }

    /// <summary>The reason a run left unfinished by an earlier process is closed with.</summary>
    public const string InterruptedReason = "The Agent API restarted while this run was open: its agent session was lost.";

    /// <summary>
    /// Prepares this module's database on start: applies its migrations (its schema and the seeded
    /// tickets), then frees the emails an earlier process claimed and never registered: it died
    /// between the two, and the email would otherwise answer "still being registered" for ever. Freed,
    /// the next delivery of that email registers its run. One API instance is assumed. Nothing to do
    /// without a database.
    /// </summary>
    public static async Task PrepareRepliesDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<RepliesDbContext>>() is not { } contexts)
            return;

        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
        await db.InboundEmails.Where(e => !e.Registered).ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>
    /// Fails the runs an earlier process left open. Their agent sessions died with it, so nobody
    /// could resume them; failed, they show why instead of a review that can never be taken. A reply
    /// that process sent and did not get to record on its run is recorded now, so its email still
    /// leaves. Runs once the host has started (<see cref="InterruptedRuns"/>): the replies are
    /// announced through the outbox. Returns how many runs it closed. Nothing to do without a database.
    /// </summary>
    public static async Task<int> CloseInterruptedRunsAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<RepliesDbContext>>() is not { } contexts)
            return 0;

        var runs = services.GetRequiredService<IRunRepository>();
        var clock = services.GetService<TimeProvider>() ?? TimeProvider.System;
        RunId[] open;

        await using (var db = await contexts.CreateDbContextAsync(cancellationToken))
        {
            open = await db.Runs.AsNoTracking()
                .Where(r => r.Status == RunStatus.Starting || r.Status == RunStatus.AwaitingReview)
                .Select(r => r.Id)
                .ToArrayAsync(cancellationToken);
        }

        foreach (var id in open)
        {
            if (await runs.FindAsync(id, cancellationToken) is not { } run)
                continue;

            var sent = await new ReplyGateway(contexts, id.Value, clock).SentAsync(cancellationToken);
            run.Fail(InterruptedReason, sent);
            await runs.UpdateAsync(run, cancellationToken);
        }

        return open.Length;
    }

    /// <summary>
    /// Back to the sample tickets with nothing said on them: runs, reviews, audit and received emails
    /// are removed, and so are the tickets opened for customers created since. The runs this process
    /// was driving are forgotten. For a demo only. Nothing to do without a database.
    /// </summary>
    public static async Task ResetRepliesDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        if (services.GetService<IDbContextFactory<RepliesDbContext>>() is not { } contexts)
            return;

        (services.GetService<IActiveRuns>() as InMemoryActiveRuns)?.Clear();

        TicketId[] samples = [.. SampleTickets.For(Language.En).Concat(SampleTickets.For(Language.Es)).Select(t => t.Id).Distinct()];
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SentReplies.ExecuteDeleteAsync(cancellationToken);
        await db.Approvals.ExecuteDeleteAsync(cancellationToken);
        await db.Rejections.ExecuteDeleteAsync(cancellationToken);
        await db.AuditEntries.ExecuteDeleteAsync(cancellationToken);
        await db.InboundEmails.ExecuteDeleteAsync(cancellationToken);
        await db.Runs.ExecuteDeleteAsync(cancellationToken);
        await db.Tickets.Where(t => !samples.Contains(t.Id)).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Each run is isolated: one DI scope per run, so its tickets, reply gateway, ledger, audit and review
    /// history are its own (in Postgres, its rows carry its run id), and the publishing handlers resolve
    /// them like any other use case. A store registered before (Postgres) wins over the in-memory one.
    /// </summary>
    public static IServiceCollection AddRunScope(this IServiceCollection services)
    {
        services.AddScoped<RunContext>();
        // Outside a host (tests, evals) there is no directory: the run reaches the sample tickets.
        services.TryAddScoped<ITicketRepository>(sp => sp.GetService<ITicketDirectory>() is { } directory
            ? new DirectoryTicketRepository(directory, Context(sp).Language)
            : SampleTickets.Store(Context(sp).Language));
        services.TryAddScoped<IReplyGateway>(sp => new InMemoryReplyGateway(Context(sp).Clock));
        services.TryAddScoped<IApprovalLedger, InMemoryApprovalLedger>();
        services.TryAddScoped<IAuditLog>(sp => new InMemoryAuditLog(Context(sp).Clock, Context(sp).AuditPath));
        services.TryAddScoped<IReviewHistory, InMemoryReviewHistory>();
        services.AddScoped<IReplyJudge>(sp => Context(sp).Judge
            ?? throw new InvalidOperationException("The run's judge was not set: open runs through Pipeline."));
        services.AddScoped<IPublishPolicy>(sp => new PublishPolicy(
            sp.GetRequiredService<ITicketRepository>(),
            AgentPermissions.EmailOnly(SupportAgent.AgentName),
            sp.GetRequiredService<IReplyGateway>(),
            sp.GetRequiredService<IReplyJudge>(),
            new PublishPolicyOptions(SupportAgent.AgentName, Context(sp).JudgeTimeout),
            sp.GetRequiredService<IReviewHistory>()));

        return services;
    }

    // The Postgres stores. Each opens a short context of its own from the factory, so the agent's
    // parallel tool calls never share one; the per-run ones keep their rows under the run's id.
    private static void AddRepliesDatabase(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextFactory<RepliesDbContext>(options => Configure(options, connectionString));
        services.AddDatabaseHealthCheck<RepliesDbContext>("replies-db");

        services.AddSingleton<IRunRepository, RunRepository>();
        services.AddSingleton<IInboundEmailLog, InboundEmailLog>();
        services.AddHostedService<InterruptedRuns>();
        // Tickets come with their customer's orders, read from the Orders module through its catalog.
        services.AddSingleton<ITicketDirectory>(sp => new TicketDirectory(Contexts(sp), sp.GetRequiredService<IOrderCatalog>()));
        services.AddSingleton<IAuditTrail, AuditTrail>();
        services.AddSingleton<IReviewRecords, ReviewRecords>();

        services.AddScoped<ITicketRepository>(sp => new TicketRepository(Contexts(sp), sp.GetRequiredService<IOrderCatalog>(), Context(sp).Language));
        services.AddScoped<IReplyGateway>(sp => new ReplyGateway(Contexts(sp), Context(sp).RunId.Value, Context(sp).Clock));
        services.AddScoped<IApprovalLedger>(sp => new ApprovalLedger(Contexts(sp), Context(sp).RunId.Value));
        services.AddScoped<IAuditLog>(sp => new AuditLog(Contexts(sp), Context(sp).RunId.Value, Context(sp).Clock));
        services.AddScoped<IReviewHistory>(sp => new ReviewHistory(Contexts(sp), Context(sp).RunId.Value));
    }

    /// <summary>Npgsql in snake_case, with the migration history inside the module's schema.</summary>
    internal static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(HistoryRepository.DefaultTableName, RepliesDbContext.Schema))
            .UseSnakeCaseNamingConvention();

    private static RunContext Context(IServiceProvider sp) => sp.GetRequiredService<RunContext>();

    private static IDbContextFactory<RepliesDbContext> Contexts(IServiceProvider sp) =>
        sp.GetRequiredService<IDbContextFactory<RepliesDbContext>>();
}
