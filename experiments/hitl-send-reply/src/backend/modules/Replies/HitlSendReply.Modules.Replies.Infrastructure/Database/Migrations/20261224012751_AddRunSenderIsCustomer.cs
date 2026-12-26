using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Replies.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddRunSenderIsCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "sender_is_customer",
                schema: "replies",
                table: "runs",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "sender_is_customer",
                schema: "replies",
                table: "runs");
        }
    }
}
