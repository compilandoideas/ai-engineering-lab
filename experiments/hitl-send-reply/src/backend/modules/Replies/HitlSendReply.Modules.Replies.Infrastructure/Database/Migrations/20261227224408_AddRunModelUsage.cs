using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddRunModelUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "input_tokens",
                schema: "replies",
                table: "runs",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "model_calls",
                schema: "replies",
                table: "runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "model_milliseconds",
                schema: "replies",
                table: "runs",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "output_tokens",
                schema: "replies",
                table: "runs",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "input_tokens",
                schema: "replies",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "model_calls",
                schema: "replies",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "model_milliseconds",
                schema: "replies",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "output_tokens",
                schema: "replies",
                table: "runs");
        }
    }
}
