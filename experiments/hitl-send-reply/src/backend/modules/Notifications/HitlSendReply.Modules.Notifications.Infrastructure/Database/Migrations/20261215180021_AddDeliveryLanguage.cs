using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HitlSendReply.Modules.Notifications.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "language",
                schema: "notifications",
                table: "deliveries",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                // Rows from before the language was kept were English.
                defaultValue: "en");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "language",
                schema: "notifications",
                table: "deliveries");
        }
    }
}
