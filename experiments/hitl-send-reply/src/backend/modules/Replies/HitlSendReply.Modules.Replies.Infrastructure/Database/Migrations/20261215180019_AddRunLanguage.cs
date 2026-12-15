using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddRunLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "language",
                schema: "replies",
                table: "runs",
                type: "character varying(2)",
                maxLength: 2,
                nullable: false,
                // Rows from before the language was kept were English.
                defaultValue: "En");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "language",
                schema: "replies",
                table: "runs");
        }
    }
}
