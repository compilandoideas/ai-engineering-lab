using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddRunProvenance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "agent_model",
                schema: "replies",
                table: "runs",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "judge_model",
                schema: "replies",
                table: "runs",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "prompt_version",
                schema: "replies",
                table: "runs",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "agent_model",
                schema: "replies",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "judge_model",
                schema: "replies",
                table: "runs");

            migrationBuilder.DropColumn(
                name: "prompt_version",
                schema: "replies",
                table: "runs");
        }
    }
}
