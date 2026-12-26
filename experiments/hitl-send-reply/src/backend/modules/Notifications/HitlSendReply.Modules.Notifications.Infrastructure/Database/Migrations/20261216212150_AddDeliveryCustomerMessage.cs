using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Notifications.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryCustomerMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "customer_message",
                schema: "notifications",
                table: "deliveries",
                type: "text",
                nullable: false,
                // Rows from before the customer's email was kept go out without the quote.
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "customer_message",
                schema: "notifications",
                table: "deliveries");
        }
    }
}
