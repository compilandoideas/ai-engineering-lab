using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class TicketsWithoutEmbeddedOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "order_currency",
                schema: "replies",
                table: "tickets");

            migrationBuilder.DropColumn(
                name: "order_estimated_delivery",
                schema: "replies",
                table: "tickets");

            migrationBuilder.DropColumn(
                name: "order_id",
                schema: "replies",
                table: "tickets");

            migrationBuilder.DropColumn(
                name: "order_shipped_on",
                schema: "replies",
                table: "tickets");

            migrationBuilder.DropColumn(
                name: "order_status",
                schema: "replies",
                table: "tickets");

            migrationBuilder.DropColumn(
                name: "order_total",
                schema: "replies",
                table: "tickets");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "order_currency",
                schema: "replies",
                table: "tickets",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "order_estimated_delivery",
                schema: "replies",
                table: "tickets",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "order_id",
                schema: "replies",
                table: "tickets",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "order_shipped_on",
                schema: "replies",
                table: "tickets",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "order_status",
                schema: "replies",
                table: "tickets",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "order_total",
                schema: "replies",
                table: "tickets",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1001", "En" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 21), "A-1042", new DateOnly(2026, 11, 12), "Shipped", 129.90m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1002", "En" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 7), "A-1077", new DateOnly(2026, 11, 3), "Delivered", 89.90m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1003", "En" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 28), "A-1103", null, "Processing", 1500.00m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1004", "En" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 20), "A-1120", new DateOnly(2026, 11, 14), "Shipped", 15.00m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1005", "En" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 10, 6), "A-0999", new DateOnly(2026, 10, 2), "Delivered", 60.00m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1001", "Es" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 21), "A-1042", new DateOnly(2026, 11, 12), "Shipped", 129.90m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1002", "Es" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 7), "A-1077", new DateOnly(2026, 11, 3), "Delivered", 89.90m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1003", "Es" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 28), "A-1103", null, "Processing", 1500.00m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1004", "Es" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 11, 20), "A-1120", new DateOnly(2026, 11, 14), "Shipped", 15.00m });

            migrationBuilder.UpdateData(
                schema: "replies",
                table: "tickets",
                keyColumns: new[] { "id", "language" },
                keyValues: new object[] { "T-1005", "Es" },
                columns: new[] { "order_currency", "order_estimated_delivery", "order_id", "order_shipped_on", "order_status", "order_total" },
                values: new object[] { "USD", new DateOnly(2026, 10, 6), "A-0999", new DateOnly(2026, 10, 2), "Delivered", 60.00m });
        }
    }
}
