using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace HitlSendReply.Modules.Orders.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "orders");

            migrationBuilder.CreateTable(
                name: "customers",
                schema: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    address = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                schema: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    shipped_on = table.Column<DateOnly>(type: "date", nullable: true),
                    estimated_delivery = table.Column<DateOnly>(type: "date", nullable: true),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orders", x => x.id);
                    table.ForeignKey(
                        name: "fk_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "orders",
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_lines",
                schema: "orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_lines", x => x.id);
                    table.ForeignKey(
                        name: "fk_order_lines_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "orders",
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "orders",
                table: "customers",
                columns: new[] { "id", "address", "created_at", "language", "name" },
                values: new object[,]
                {
                    { new Guid("1dcce7d3-6a49-47c5-7731-2f36b95f0d0f"), "lucia.fernandez@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "es", "Lucia Fernandez" },
                    { new Guid("51a79c42-994a-1a1b-2d5a-f1a02ab1b0de"), "mateo.rojas@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "es", "Mateo Rojas" },
                    { new Guid("61332853-ccc8-1f92-9c43-0c09e06540a7"), "maria.gomez@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "en", "Maria Gomez" },
                    { new Guid("67557862-1ed4-c7ff-6819-226782c53f18"), "chat-session-88", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "en", "Chat session 88" },
                    { new Guid("c5580859-ec2c-9792-38e3-ec613340fd4e"), "joao.silva@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "en", "Joao Silva" },
                    { new Guid("cc09827a-578a-d0db-1dc3-b14867346f9c"), "diego.munoz@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "es", "Diego Munoz" },
                    { new Guid("ed3f2226-e7e0-f961-7732-9e1f6b2c6bf7"), "li.wang@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "en", "Li Wang" },
                    { new Guid("fa7a42e7-92b5-1206-a1b1-1b6930d1f97b"), "valentina.soto@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "es", "Valentina Soto" },
                    { new Guid("fb131974-aecc-abd3-3922-1b68f9b5e87e"), "ana.perez@example.com", new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "en", "Ana Perez" }
                });

            migrationBuilder.InsertData(
                schema: "orders",
                table: "orders",
                columns: new[] { "id", "created_at", "currency", "customer_id", "estimated_delivery", "number", "shipped_on", "status" },
                values: new object[,]
                {
                    { new Guid("19830358-24ce-a647-a0c6-ecbcd9acad61"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("fa7a42e7-92b5-1206-a1b1-1b6930d1f97b"), new DateOnly(2026, 11, 28), "A-1103", null, "Processing" },
                    { new Guid("2988a140-0a18-3d14-7282-7d51b3d74ded"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("ed3f2226-e7e0-f961-7732-9e1f6b2c6bf7"), new DateOnly(2026, 11, 7), "A-1077", new DateOnly(2026, 11, 3), "Delivered" },
                    { new Guid("58df03e7-47a3-ea91-30b6-b2fa2b9b7604"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("fb131974-aecc-abd3-3922-1b68f9b5e87e"), new DateOnly(2026, 11, 21), "A-1042", new DateOnly(2026, 11, 12), "Shipped" },
                    { new Guid("5c505332-6b68-594c-d633-6a6cdb838fe8"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("67557862-1ed4-c7ff-6819-226782c53f18"), new DateOnly(2026, 11, 20), "A-1120", new DateOnly(2026, 11, 14), "Shipped" },
                    { new Guid("64d01789-478e-07f6-f76b-c242da4b5086"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("1dcce7d3-6a49-47c5-7731-2f36b95f0d0f"), new DateOnly(2026, 11, 21), "A-1042", new DateOnly(2026, 11, 12), "Shipped" },
                    { new Guid("74aa27fb-71b1-5ad6-d6c7-82f8f7de0b18"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("61332853-ccc8-1f92-9c43-0c09e06540a7"), new DateOnly(2026, 10, 6), "A-0999", new DateOnly(2026, 10, 2), "Delivered" },
                    { new Guid("a1bb0a18-9f8d-5772-4e10-f5f5e38b5c52"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("c5580859-ec2c-9792-38e3-ec613340fd4e"), new DateOnly(2026, 11, 28), "A-1103", null, "Processing" },
                    { new Guid("b846c906-71a1-9fc6-431c-c8cd1f4c6eca"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("cc09827a-578a-d0db-1dc3-b14867346f9c"), new DateOnly(2026, 10, 6), "A-0999", new DateOnly(2026, 10, 2), "Delivered" },
                    { new Guid("be01f552-26c3-a0f2-f4ba-100c69eec862"), new DateTimeOffset(new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", new Guid("51a79c42-994a-1a1b-2d5a-f1a02ab1b0de"), new DateOnly(2026, 11, 7), "A-1077", new DateOnly(2026, 11, 3), "Delivered" }
                });

            migrationBuilder.InsertData(
                schema: "orders",
                table: "order_lines",
                columns: new[] { "id", "name", "order_id", "position", "quantity", "unit_price" },
                values: new object[,]
                {
                    { new Guid("05844032-b27a-3874-1bf3-8b94c5e36a9f"), "Juego de café de cerámica", new Guid("be01f552-26c3-a0f2-f4ba-100c69eec862"), 0, 1, 89.90m },
                    { new Guid("1fe7f2b3-1c10-32fa-5aa6-033d68460170"), "Phone case", new Guid("5c505332-6b68-594c-d633-6a6cdb838fe8"), 0, 1, 15.00m },
                    { new Guid("36e43a69-6411-2c06-a5ca-923c3c948b98"), "Laptop", new Guid("a1bb0a18-9f8d-5772-4e10-f5f5e38b5c52"), 0, 1, 1400.00m },
                    { new Guid("38fe01f9-fd1b-0428-d291-df33572e8134"), "Audífonos inalámbricos", new Guid("64d01789-478e-07f6-f76b-c242da4b5086"), 0, 1, 99.90m },
                    { new Guid("39bff4f9-48b2-95aa-e34e-482a47d6f39b"), "Lámpara de escritorio", new Guid("b846c906-71a1-9fc6-431c-c8cd1f4c6eca"), 0, 2, 30.00m },
                    { new Guid("5424456d-c506-2e26-0d1b-f6d77a6ce7b7"), "Spare ear cushions", new Guid("58df03e7-47a3-ea91-30b6-b2fa2b9b7604"), 1, 2, 15.00m },
                    { new Guid("55924ec5-c42f-9f62-a9b4-a6b14eed7683"), "Almohadillas de repuesto", new Guid("64d01789-478e-07f6-f76b-c242da4b5086"), 1, 2, 15.00m },
                    { new Guid("5c47e4c0-e5cf-bff8-7f9e-5f899762f5d9"), "Funda para notebook", new Guid("19830358-24ce-a647-a0c6-ecbcd9acad61"), 1, 2, 50.00m },
                    { new Guid("60b1129b-398f-ec40-3844-8555ebfca360"), "Wireless headphones", new Guid("58df03e7-47a3-ea91-30b6-b2fa2b9b7604"), 0, 1, 99.90m },
                    { new Guid("646bcfa5-8138-1486-d60d-571eec837458"), "Notebook", new Guid("19830358-24ce-a647-a0c6-ecbcd9acad61"), 0, 1, 1400.00m },
                    { new Guid("6c8d0fa8-376b-5c54-a174-c46ea96c35ae"), "Ceramic coffee set", new Guid("2988a140-0a18-3d14-7282-7d51b3d74ded"), 0, 1, 89.90m },
                    { new Guid("8267de3c-e58f-5363-07ec-9f5d20d91b5f"), "Desk lamp", new Guid("74aa27fb-71b1-5ad6-d6c7-82f8f7de0b18"), 0, 2, 30.00m },
                    { new Guid("a8503c72-9a32-ed62-6930-6f9c4573a4d8"), "Laptop sleeve", new Guid("a1bb0a18-9f8d-5772-4e10-f5f5e38b5c52"), 1, 2, 50.00m }
                });

            migrationBuilder.CreateIndex(
                name: "ix_customers_address",
                schema: "orders",
                table: "customers",
                column: "address",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_order_lines_order_id",
                schema: "orders",
                table: "order_lines",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "ix_orders_customer_id_number",
                schema: "orders",
                table: "orders",
                columns: new[] { "customer_id", "number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_lines",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "orders",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "customers",
                schema: "orders");
        }
    }
}
