using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Inbox.Mailbox.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MessageId",
                schema: "mailbox",
                table: "inbound_emails",
                type: "character varying(998)",
                maxLength: 998,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_inbound_emails_MessageId",
                schema: "mailbox",
                table: "inbound_emails",
                column: "MessageId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_inbound_emails_MessageId",
                schema: "mailbox",
                table: "inbound_emails");

            migrationBuilder.DropColumn(
                name: "MessageId",
                schema: "mailbox",
                table: "inbound_emails");
        }
    }
}
