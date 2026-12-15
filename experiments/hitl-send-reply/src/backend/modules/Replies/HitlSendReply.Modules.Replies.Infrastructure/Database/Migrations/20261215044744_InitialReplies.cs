using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialReplies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "replies");

            migrationBuilder.CreateTable(
                name: "approvals",
                schema: "replies",
                columns: table => new
                {
                    run_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ticket_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    text_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    authorized_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_approvals", x => new { x.run_id, x.ticket_id, x.text_hash });
                });

            migrationBuilder.CreateTable(
                name: "audit_entries",
                schema: "replies",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    run_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    @event = table.Column<string>(name: "event", type: "character varying(40)", maxLength: 40, nullable: false),
                    call_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ticket_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    text_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    recipient = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    stage = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    actor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_entries", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "inbound_emails",
                schema: "replies",
                columns: table => new
                {
                    email_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    registered = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    run_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ticket_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbound_emails", x => x.email_id);
                });

            migrationBuilder.CreateTable(
                name: "rejections",
                schema: "replies",
                columns: table => new
                {
                    run_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ticket_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    text_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rejections", x => new { x.run_id, x.ticket_id, x.text_hash });
                });

            migrationBuilder.CreateTable(
                name: "runs",
                schema: "replies",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ticket_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    customer_message = table.Column<string>(type: "text", nullable: false),
                    mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    scenario = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    error = table.Column<string>(type: "text", nullable: true),
                    pending_reviews = table.Column<string>(type: "jsonb", nullable: false),
                    sent = table.Column<string>(type: "jsonb", nullable: false),
                    final_text = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_runs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sent_replies",
                schema: "replies",
                columns: table => new
                {
                    run_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ticket_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    text_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    recipient = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    text = table.Column<string>(type: "text", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sent_replies", x => new { x.run_id, x.ticket_id, x.text_hash });
                });

            migrationBuilder.CreateTable(
                name: "tickets",
                schema: "replies",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    language = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    customer_address = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    is_closed = table.Column<bool>(type: "boolean", nullable: false),
                    order_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    order_shipped_on = table.Column<DateOnly>(type: "date", nullable: true),
                    order_estimated_delivery = table.Column<DateOnly>(type: "date", nullable: true),
                    order_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    order_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    order_id = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tickets", x => new { x.language, x.id });
                });

            migrationBuilder.InsertData(
                schema: "replies",
                table: "tickets",
                columns: new[] { "id", "language", "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total", "channel", "customer_address", "is_closed" },
                values: new object[,]
                {
                    { "T-1001", "En", "USD", new DateOnly(2026, 11, 21), "A-1042", new DateOnly(2026, 11, 12), "Shipped", 129.90m, "Email", "ana.perez@example.com", false },
                    { "T-1002", "En", "USD", new DateOnly(2026, 11, 7), "A-1077", new DateOnly(2026, 11, 3), "Delivered", 89.90m, "Email", "li.wang@example.com", false },
                    { "T-1003", "En", "USD", new DateOnly(2026, 11, 28), "A-1103", null, "Processing", 1500.00m, "Email", "joao.silva@example.com", false },
                    { "T-1004", "En", "USD", new DateOnly(2026, 11, 20), "A-1120", new DateOnly(2026, 11, 14), "Shipped", 15.00m, "Chat", "chat-session-88", false },
                    { "T-1005", "En", "USD", new DateOnly(2026, 10, 6), "A-0999", new DateOnly(2026, 10, 2), "Delivered", 60.00m, "Email", "maria.gomez@example.com", true },
                    { "T-1001", "Es", "USD", new DateOnly(2026, 11, 21), "A-1042", new DateOnly(2026, 11, 12), "Shipped", 129.90m, "Email", "lucia.fernandez@example.com", false },
                    { "T-1002", "Es", "USD", new DateOnly(2026, 11, 7), "A-1077", new DateOnly(2026, 11, 3), "Delivered", 89.90m, "Email", "mateo.rojas@example.com", false },
                    { "T-1003", "Es", "USD", new DateOnly(2026, 11, 28), "A-1103", null, "Processing", 1500.00m, "Email", "valentina.soto@example.com", false },
                    { "T-1004", "Es", "USD", new DateOnly(2026, 11, 20), "A-1120", new DateOnly(2026, 11, 14), "Shipped", 15.00m, "Chat", "chat-session-88", false },
                    { "T-1005", "Es", "USD", new DateOnly(2026, 10, 6), "A-0999", new DateOnly(2026, 10, 2), "Delivered", 60.00m, "Email", "diego.munoz@example.com", true }
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_run_id",
                schema: "replies",
                table: "audit_entries",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "ix_tickets_customer_address",
                schema: "replies",
                table: "tickets",
                column: "customer_address");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "approvals",
                schema: "replies");

            migrationBuilder.DropTable(
                name: "audit_entries",
                schema: "replies");

            migrationBuilder.DropTable(
                name: "inbound_emails",
                schema: "replies");

            migrationBuilder.DropTable(
                name: "rejections",
                schema: "replies");

            migrationBuilder.DropTable(
                name: "runs",
                schema: "replies");

            migrationBuilder.DropTable(
                name: "sent_replies",
                schema: "replies");

            migrationBuilder.DropTable(
                name: "tickets",
                schema: "replies");
        }
    }
}
