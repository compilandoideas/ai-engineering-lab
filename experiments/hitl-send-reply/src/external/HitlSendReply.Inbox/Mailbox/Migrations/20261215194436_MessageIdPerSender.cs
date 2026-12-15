using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Inbox.Mailbox.Migrations
{
    /// <inheritdoc />
    public partial class MessageIdPerSender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_inbound_emails_MessageId",
                schema: "mailbox",
                table: "inbound_emails");

            migrationBuilder.CreateIndex(
                name: "IX_inbound_emails_From_MessageId",
                schema: "mailbox",
                table: "inbound_emails",
                columns: new[] { "From", "MessageId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_inbound_emails_From_MessageId",
                schema: "mailbox",
                table: "inbound_emails");

            migrationBuilder.CreateIndex(
                name: "IX_inbound_emails_MessageId",
                schema: "mailbox",
                table: "inbound_emails",
                column: "MessageId",
                unique: true);
        }
    }
}
